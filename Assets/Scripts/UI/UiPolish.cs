using System;
using System.Collections;
using System.Collections.Generic;
using ThreeDragons.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 메뉴 입력, 툴팁, 화면 진입과 알림 연출.
    /// </summary>
    public static class UiPolish
    {
        // ---------- 부착 ----------

        /// <summary>버튼/행에 호버·프레스 피드백을 붙입니다(중복 방지).</summary>
        public static UiHoverFx Attach(Button button)
        {
            if (button == null) return null;
            UiHoverFx fx = button.GetComponent<UiHoverFx>();
            if (fx == null)
                fx = button.gameObject.AddComponent<UiHoverFx>();
            fx.Bind(button);
            return fx;
        }

        /// <summary>아이콘 버튼용 지연 툴팁. text가 비면 이름으로 자동 설명.</summary>
        public static void SetTooltip(Button button, string text)
        {
            UiHoverFx fx = Attach(button);
            if (fx != null) fx.Tooltip = text;
        }

        /// <summary>버튼 이름/라벨에서 툴팁 설명을 찾습니다(없으면 null).</summary>
        public static string AutoTooltip(string objectName, string label)
        {
            string key = (objectName ?? "") + "|" + (label ?? "");
            foreach (KeyValuePair<string, string> pair in TooltipTexts)
                if (key.IndexOf(pair.Key, StringComparison.Ordinal) >= 0)
                    return pair.Value;
            return null;
        }

        private static readonly Dictionary<string, string> TooltipTexts =
            new Dictionary<string, string>
        {
            { "TabOfficers", "장수 목록·상세 보기" },
            { "TabMap", "천하 지도에서 도시 명령" },
            { "EndTurn", "이번 달을 마치고 다음 달로" },
            { "저장", "현재 진행을 슬롯에 저장" },
            { "불러오기", "저장한 진행 불러오기" },
            { "등용", "재야 장수 등용 · 거병" },
            { "신무장", "새 장수를 만들어 등록" },
            { "외교", "동맹·불가침·선전포고" },
            { "내정", "자동화 구독 · 병종 투자" },
            { "기록", "사건 기록 보기" },
            { "설정", "소리·언어·해상도 설정" },
            { "도움말", "조작법과 시스템 설명" },
            { "타이틀", "타이틀 화면으로 돌아가기" },
            { "새 게임", "시나리오를 골라 천하 쟁패 시작" },
            { "장수 도감", "장수 1,094명의 능력치 열람" },
            { "지도 보기", "도시 120개의 지도 열람" },
            { "뒤로", "이전 화면으로 (ESC)" },
            { "Save", "Save progress to a slot" },
            { "Load", "Load saved progress" },
            { "End Turn", "Finish this month" },
        };

        // ---------- 캐스케이드 진입 ----------

        /// <summary>
        /// 배치를 유지한 채 메뉴를 함께 드러냅니다.
        /// </summary>
        public static void Cascade(RectTransform root, float stagger = 0.045f,
            int maxItems = 24)
        {
            if (root == null) return;
            UiPolishRunner runner = UiPolishRunner.Ensure(root);
            runner.StartCoroutine(CascadeRoutine(root, stagger, maxItems));
        }

        private static IEnumerator CascadeRoutine(RectTransform root,
            float stagger, int maxItems)
        {
            var items = new List<RectTransform>();
            CollectCascadeItems(root, items, maxItems);
            var groups = new List<CanvasGroup>();
            foreach (var item in items)
            {
                var group = item.GetComponent<CanvasGroup>();
                if (!group) group = item.gameObject.AddComponent<CanvasGroup>();
                groups.Add(group);
            }
            // Keep the whole menu within one brief transition, regardless of row count.
            float delay = Mathf.Min(Mathf.Min(.012f, stagger), .06f / Mathf.Max(1, items.Count));
            for (float t = 0; t < .34f; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < groups.Count; i++)
                    if (groups[i]) groups[i].alpha = Mathf.SmoothStep(.25f, 1, (t - i * delay) / .28f);
                yield return null;
            }
            foreach (var group in groups) if (group) group.alpha = 1;
        }

        /// <summary>다음 프레임에 캐스케이드(행이 채워진 뒤 실행).</summary>
        public static void CascadeNextFrame(RectTransform root,
            float stagger = 0.03f, int maxItems = 18)
        {
            if (root == null) return;
            UiPolishRunner.Ensure(root).StartCoroutine(
                CascadeDelayed(root, stagger, maxItems));
        }

        private static IEnumerator CascadeDelayed(RectTransform root,
            float stagger, int maxItems)
        {
            yield return null;
            yield return null;
            if (root != null) Cascade(root, stagger, maxItems);
        }

        private static void CollectCascadeItems(RectTransform root,
            List<RectTransform> items, int maxItems)
        {
            // 직계 자식 중 버튼을 우선, 없으면 한 단계 더 내려갑니다.
            for (int i = 0; i < root.childCount && items.Count < maxItems; i++)
            {
                Transform child = root.GetChild(i);
                if (child.GetComponent<Button>() != null)
                    items.Add(child.GetComponent<RectTransform>());
            }
            if (items.Count > 0) return;
            for (int i = 0; i < root.childCount && items.Count < maxItems; i++)
            {
                Transform child = root.GetChild(i);
                Button[] buttons =
                    child.GetComponentsInChildren<Button>(false);
                foreach (Button b in buttons)
                {
                    if (items.Count >= maxItems) break;
                    items.Add(b.GetComponent<RectTransform>());
                }
            }
        }

        // ---------- 토스트 알림 ----------

        private static readonly Queue<string> _toastQueue =
            new Queue<string>();
        private static bool _toastShowing;

        /// <summary>
        /// 결과/이벤트 알림이 아래에서 미끄러져 들어왔다 사라집니다.
        /// 갑자기 텍스트가 바뀌는 대신 시선이 따라가는 연출.
        /// </summary>
        public static void Toast(RectTransform parent, string text)
        {
            if (parent == null || string.IsNullOrEmpty(text)) return;
            _toastQueue.Enqueue(text);
            if (_toastShowing) return;
            _toastShowing = true;
            UiPolishRunner.Ensure(parent)
                .StartCoroutine(ToastRoutine(parent));
        }

        private static IEnumerator ToastRoutine(RectTransform parent)
        {
            while (_toastQueue.Count > 0 && parent != null)
            {
                string text = _toastQueue.Dequeue();
                RectTransform panel = UiFactory.CreatePanel(parent, "Toast",
                    new Color(0.08f, 0.08f, 0.11f, 0.94f));
                panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
                panel.pivot = new Vector2(0.5f, 0f);
                float width = Mathf.Clamp(120f + text.Length * 15f,
                    320f, 860f);
                panel.sizeDelta = new Vector2(width, 52f);
                panel.anchoredPosition = new Vector2(0f, -64f);
                panel.GetComponent<Image>().raycastTarget = false;
                UiTheme.AddFrame(panel, UiTheme.Gold);

                GameObject starGo = new GameObject("Star",
                    typeof(RectTransform));
                starGo.transform.SetParent(panel, false);
                RectTransform starRt =
                    starGo.GetComponent<RectTransform>();
                starRt.anchorMin = starRt.anchorMax = new Vector2(0f, 0.5f);
                starRt.pivot = new Vector2(0f, 0.5f);
                starRt.anchoredPosition = new Vector2(14f, 0f);
                starRt.sizeDelta = new Vector2(26f, 26f);
                Image star = starGo.AddComponent<Image>();
                star.sprite = MinigameFx.StarSprite();
                star.color = UiTheme.GoldBright;
                star.raycastTarget = false;

                Text label = UiFactory.CreateText(panel, "ToastText", text,
                    19, UiFactory.TextMain, TextAnchor.MiddleCenter);
                UiFactory.Stretch(label.rectTransform);
                label.rectTransform.offsetMin = new Vector2(44f, 2f);
                label.rectTransform.offsetMax = new Vector2(-14f, -2f);
                label.raycastTarget = false;

                CanvasGroup group =
                    panel.gameObject.AddComponent<CanvasGroup>();
                group.blocksRaycasts = false;
                // 진입: 아래에서 슬라이드+페이드, 유지, 퇴장
                float t = 0f;
                while (t < 0.38f && panel != null)
                {
                    t += Time.unscaledDeltaTime;
                    float e = UiTransitions.EaseOutCubic(
                        Mathf.Clamp01(t / 0.38f));
                    panel.anchoredPosition =
                        new Vector2(0f, Mathf.Lerp(-64f, 26f, e));
                    group.alpha = Mathf.Clamp01(t / 0.22f);
                    yield return null;
                }
                float hold = 0f;
                while (hold < 2.2f && panel != null)
                {
                    hold += Time.unscaledDeltaTime;
                    yield return null;
                }
                t = 0f;
                while (t < 0.34f && panel != null)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / 0.34f);
                    panel.anchoredPosition =
                        new Vector2(0f, Mathf.Lerp(26f, -64f,
                            UiTransitions.EaseInOutCubic(k)));
                    group.alpha = 1f - k;
                    yield return null;
                }
                if (panel != null)
                    UnityEngine.Object.Destroy(panel.gameObject);
            }
            _toastShowing = false;
        }

        // ---------- 숫자 카운트업 ----------

        /// <summary>
        /// 상태바 숫자(자금/병력 등)가 굴러가며 바뀝니다.
        /// format은 표시할 숫자들을 받아 전체 문자열을 만듭니다.
        /// </summary>
        public static void CountUp(Text text, int[] from, int[] to,
            Func<int[], string> format, float duration = 0.55f)
        {
            if (text == null || from == null || to == null ||
                from.Length != to.Length)
            {
                if (text != null && format != null) text.text = format(to);
                return;
            }
            bool same = true;
            for (int i = 0; i < from.Length; i++)
                if (from[i] != to[i]) same = false;
            if (same) { text.text = format(to); return; }
            UiPolishRunner.Ensure(text.rectTransform)
                .StartCoroutine(CountUpRoutine(text, from, to, format,
                    duration));
        }

        private static IEnumerator CountUpRoutine(Text text, int[] from,
            int[] to, Func<int[], string> format, float duration)
        {
            float t = 0f;
            int[] current = new int[from.Length];
            while (t < duration && text != null)
            {
                t += Time.unscaledDeltaTime;
                float e = UiTransitions.EaseOutCubic(
                    Mathf.Clamp01(t / duration));
                for (int i = 0; i < from.Length; i++)
                    current[i] = Mathf.RoundToInt(
                        Mathf.Lerp(from[i], to[i], e));
                text.text = format(current);
                yield return null;
            }
            if (text != null) text.text = format(to);
        }

        // ---------- 탭 인디케이터 ----------

        /// <summary>
        /// 선택 탭 아래 금색 밑줄이 미끄러져 이동합니다.
        /// parent는 탭들과 같은 부모, target은 선택된 탭 버튼.
        /// </summary>
        public static RectTransform TabIndicator(RectTransform parent,
            RectTransform target)
        {
            if (parent == null || target == null) return null;
            Transform existing = parent.Find("TabIndicator");
            RectTransform bar;
            if (existing == null)
            {
                GameObject go = new GameObject("TabIndicator",
                    typeof(RectTransform));
                go.transform.SetParent(parent, false);
                bar = go.GetComponent<RectTransform>();
                Image img = go.AddComponent<Image>();
                img.sprite = UiTheme.DividerSprite();
                img.type = Image.Type.Sliced;
                img.color = UiTheme.GoldBright;
                img.raycastTarget = false;
                bar.anchorMin = bar.anchorMax = new Vector2(0f, 1f);
                bar.pivot = new Vector2(0f, 1f);
                bar.sizeDelta = new Vector2(target.rect.width, 5f);
                bar.anchoredPosition = IndicatorPos(target);
                return bar;
            }
            bar = existing.GetComponent<RectTransform>();
            UiPolishRunner.Ensure(parent)
                .StartCoroutine(TabIndicatorRoutine(bar, target));
            return bar;
        }

        private static Vector2 IndicatorPos(RectTransform target)
        {
            Vector2 pos = target.anchoredPosition;
            // 탭 버튼 pivot이 (0,1) 기준이라 아래쪽에 붙입니다.
            return new Vector2(pos.x + 6f,
                pos.y - target.rect.height - 1f);
        }

        private static IEnumerator TabIndicatorRoutine(RectTransform bar,
            RectTransform target)
        {
            Vector2 from = bar.anchoredPosition;
            Vector2 to = IndicatorPos(target);
            float fromW = bar.sizeDelta.x;
            float toW = target.rect.width - 12f;
            float t = 0f;
            while (t < 0.28f && bar != null)
            {
                t += Time.unscaledDeltaTime;
                float e = UiTransitions.EaseOutCubic(
                    Mathf.Clamp01(t / 0.28f));
                bar.anchoredPosition = Vector2.Lerp(from, to, e);
                bar.sizeDelta = new Vector2(Mathf.Lerp(fromW, toW, e), 5f);
                yield return null;
            }
            if (bar != null)
            {
                bar.anchoredPosition = to;
                bar.sizeDelta = new Vector2(toW, 5f);
            }
        }

        // ---------- 로딩 오버레이 ----------

        /// <summary>
        /// 게임 시작/불러오기 시 먹물 프로그레스 바가 차오르고,
        /// 중간 지점(midpoint)에서 실제 구축을 실행합니다.
        /// 구축이 동기식이라 바는 연출이지만, 뚝 끊기는 느낌을 없앱니다.
        /// </summary>
        public static void LoadingOverlay(RectTransform parent,
            string label, Action midpoint)
        {
            if (parent == null)
            {
                if (midpoint != null) midpoint();
                return;
            }
            if (SoundManager.Instance != null)
                SoundManager.Instance.PlaySfx("plateSlide");
            UiPolishRunner.Ensure(parent).StartCoroutine(
                LoadingRoutine(parent, label, midpoint));
        }

        private static IEnumerator LoadingRoutine(RectTransform parent,
            string label, Action midpoint)
        {
            RectTransform overlay = UiFactory.CreateFullPanel(parent,
                "LoadingOverlay", new Color(0.04f, 0.04f, 0.07f, 0.92f));
            CanvasGroup group =
                overlay.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            Text title = UiFactory.CreateText(overlay, "LoadingTitle",
                label ?? "", 30, UiTheme.GoldBright,
                TextAnchor.MiddleCenter);
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.anchorMin =
                title.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            title.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition = new Vector2(0f, 54f);
            title.rectTransform.sizeDelta = new Vector2(700f, 44f);
            title.raycastTarget = false;

            // 바 트랙 + 먹물 채움 + 금색 끝선
            RectTransform track = UiFactory.CreatePanel(overlay,
                "LoadingTrack", new Color(0.16f, 0.15f, 0.18f, 1f));
            track.anchorMin = track.anchorMax = new Vector2(0.5f, 0.5f);
            track.pivot = new Vector2(0.5f, 0.5f);
            track.anchoredPosition = new Vector2(0f, 0f);
            track.sizeDelta = new Vector2(520f, 16f);
            track.GetComponent<Image>().raycastTarget = false;
            UiTheme.AddFrame(track, UiTheme.Gold);

            RectTransform fill = UiFactory.CreatePanel(track,
                "LoadingFill", UiTheme.Gold);
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(0f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.anchoredPosition = new Vector2(2f, 0f);
            fill.sizeDelta = new Vector2(0f, -4f);
            fill.GetComponent<Image>().raycastTarget = false;

            Text percent = UiFactory.CreateText(overlay, "LoadingPercent",
                "0%", 20, UiFactory.TextSub, TextAnchor.MiddleCenter);
            percent.rectTransform.anchorMin =
                percent.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            percent.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            percent.rectTransform.anchoredPosition = new Vector2(0f, -42f);
            percent.rectTransform.sizeDelta = new Vector2(300f, 32f);
            percent.raycastTarget = false;

            bool built = false;
            float t = 0f;
            const float duration = 0.85f;
            while (t < duration && overlay != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                group.alpha = Mathf.Clamp01(t / 0.18f);
                float e = UiTransitions.EaseInOutCubic(k);
                fill.sizeDelta = new Vector2(516f * e, -4f);
                percent.text = Mathf.RoundToInt(e * 100f) + "%";
                if (!built && k >= 0.55f)
                {
                    built = true;
                    if (midpoint != null) midpoint();
                    // 구축으로 새 화면이 오버레이 아래 깔렸으니 맨 위로
                    overlay.SetAsLastSibling();
                }
                yield return null;
            }
            if (!built && midpoint != null) midpoint();
            float fade = 0f;
            while (fade < 0.3f && overlay != null)
            {
                fade += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(fade / 0.3f);
                yield return null;
            }
            if (overlay != null)
                UnityEngine.Object.Destroy(overlay.gameObject);
        }

        // ---------- 공용 스프라이트 ----------

        private static Texture2D _cursorTexture;

        /// <summary>
        /// 클릭 가능한 요소 위에서 손가락 커서로 바꿉니다(데스크톱).
        /// 안드로이드에서는 아무 일도 일어나지 않습니다.
        /// </summary>
        public static void SetPointerCursor(bool pointer)
        {
            if (!pointer)
            {
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
                return;
            }
            if (_cursorTexture == null)
            {
                const int s = 32;
                // 커서 텍스처 규격: RGBA32, 밉맵 없음, 읽기 가능,
                // alphaIsTransparency — 아니면 Unity가 경고를 냅니다
                _cursorTexture = new Texture2D(s, s,
                    TextureFormat.RGBA32, false);
                _cursorTexture.filterMode = FilterMode.Bilinear;
                _cursorTexture.wrapMode = TextureWrapMode.Clamp;
                for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    // 단순한 화살표+손가락 느낌의 금색 포인터
                    float fx = x / (float)s;
                    float fy = 1f - y / (float)s;
                    bool inside = fx < 0.55f && fy > fx * 1.15f &&
                                  fy < 0.95f;
                    bool edge = inside && (fx < 0.08f ||
                        fy > 0.88f || fy < fx * 1.15f + 0.10f);
                    _cursorTexture.SetPixel(x, y, !inside
                        ? new Color(0, 0, 0, 0)
                        : edge ? new Color(0.12f, 0.09f, 0.03f, 1f)
                               : new Color(1f, 0.84f, 0.42f, 1f));
                }
                _cursorTexture.Apply(false, false);
            }
            Cursor.SetCursor(_cursorTexture, new Vector2(3f, 2f),
                CursorMode.Auto);
        }
    }

    /// <summary>UiPolish 코루틴 실행자 (화면이 바뀌어도 살아남음).</summary>
    public class UiPolishRunner : MonoBehaviour
    {
        private static UiPolishRunner _instance;

        public static UiPolishRunner Ensure(Transform parent)
        {
            // 화면 루트 아래에 두면 비활성화 시 코루틴이 시작되지
            // 않으므로 항상 활성 상태인 독립 호스트로 분리합니다.
            if (_instance != null)
            {
                if (!_instance.gameObject.activeSelf)
                    _instance.gameObject.SetActive(true);
                return _instance;
            }
            GameObject go = new GameObject("UiPolishRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.SetActive(true);
            _instance = go.AddComponent<UiPolishRunner>();
            return _instance;
        }
    }

    /// <summary>
    /// The button face and its shadow travel together without changing layout offsets.
    /// </summary>
    public class UiHoverFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler, ISubmitHandler
    {
        public string Tooltip;
        private Button _button;
        private RectTransform _rt;
        private Image _glow;
        private Shadow _edge;
        private bool _hover, _selected, _held;
        private int _pointer;
        private Vector3 _rest, _applied;
        private float _depth, _glowT, _pressUntil;
        private Coroutine _tooltipRoutine;

        public void SetSelected(bool selected) { _selected = selected; }

        public void Bind(Button button)
        {
            if (_button) return;
            _button = button;
            _rt = (RectTransform)button.transform;
            var label = GetComponentInChildren<Text>();
            if (label) Tooltip = UiPolish.AutoTooltip(name, label.text);
            // Keep transparent world hit targets and their labels free of rectangular trim.
            if (!button.image || button.image.color.a < .1f || button.image.sprite != UiTheme.ButtonSprite()) return;
            _edge = gameObject.AddComponent<Shadow>();
            _edge.effectColor = new Color(.055f,.024f,.012f,.85f);
            _edge.effectDistance = new Vector2(0,-3);
            var trim = UiFactory.CreateFullPanel(_rt,"HoverGlow",Color.clear);
            trim.offsetMin = Vector2.one;
            trim.offsetMax = -Vector2.one;
            _glow = trim.GetComponent<Image>();
            _glow.sprite = UiTheme.FrameSprite();
            _glow.type = Image.Type.Sliced;
            _glow.raycastTarget = false;
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (!_button || !_button.IsInteractable()) return;
            _hover = true;
            UiPolish.SetPointerCursor(true);
            if (!string.IsNullOrEmpty(Tooltip) && _tooltipRoutine == null)
                _tooltipRoutine = StartCoroutine(TooltipRoutine());
        }

        public void OnPointerExit(PointerEventData e)
        {
            if (!_hover) return;
            _hover = false;
            UiPolish.SetPointerCursor(false);
            if (_tooltipRoutine != null) StopCoroutine(_tooltipRoutine);
            _tooltipRoutine = null;
            UiTooltip.Hide();
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (_held || e.button != PointerEventData.InputButton.Left || !_button.IsInteractable()) return;
            _held = true;
            _pointer = e.pointerId;
            Press();
        }

        private void Press()
        {
            _pressUntil = Time.unscaledTime + .085f;
            if (_depth == 0) _rest = _rt.localScale;
            Apply(Mathf.Max(.28f, _depth));
            if (SoundManager.Instance) SoundManager.Instance.PlaySfx("plateDown");
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!_held || e.pointerId != _pointer) return;
            _held = false;
            if (_hover && _button.IsInteractable() && e.eligibleForClick && SoundManager.Instance)
                SoundManager.Instance.PlaySfx("plateUp");
        }

        public void OnSubmit(BaseEventData e)
        {
            if (isActiveAndEnabled && _button.IsInteractable()) Press();
        }

        private void Apply(float depth)
        {
            _depth = depth;
            _applied = Vector3.Scale(_rest, new Vector3(1-.012f*depth,1-.055f*depth,1));
            _rt.localScale = _applied;
            if (_edge) _edge.effectDistance = new Vector2(0, -3f + 2.75f*depth);
        }

        private void OnApplicationFocus(bool focus) { if (!focus) _held = false; }

        private void OnDisable()
        {
            OnPointerExit(null);
            _held = false;
            _pressUntil = 0;
            if (_depth > 0 && _rt) Apply(0);
            _glowT = 0;
            if (_glow) _glow.color = Color.clear;
        }

        private void LateUpdate()
        {
            if (!_button) return;
            if (_depth > 0)
            {
                if (!_button.IsInteractable()) _held = false;
                if (_rt.localScale != _applied) _rest = _rt.localScale;
                bool pressing = _held || Time.unscaledTime < _pressUntil;
                float step = Time.unscaledDeltaTime / (pressing ? .075f : .18f);
                if (!pressing || _depth < 1 || _rt.localScale != _applied)
                    Apply(Mathf.MoveTowards(_depth, pressing ? 1 : 0, step));
            }
            if (!_glow) return;
            float target = _selected ? .62f : _hover && _button.IsInteractable() ? .36f : 0;
            _glowT = Mathf.MoveTowards(_glowT,target,Time.unscaledDeltaTime*3);
            _glow.color = new Color(1,.8f,.45f,_glowT*(1-_depth*.8f));
        }

        private IEnumerator TooltipRoutine()
        {
            float t = 0f;
            while (t < 0.55f)
            {
                t += Time.unscaledDeltaTime;
                if (!_hover) yield break;
                yield return null;
            }
            if (_hover && _rt != null)
                UiTooltip.Show(_rt, Tooltip);
        }
    }

    /// <summary>지연 툴팁: 금테 프레임 패널이 버튼 아래에 페이드인.</summary>
    public static class UiTooltip
    {
        private static RectTransform _panel;
        private static Text _text;
        private static CanvasGroup _group;

        public static void Show(RectTransform anchor, string text)
        {
            if (anchor == null || string.IsNullOrEmpty(text)) return;
            Canvas canvas = anchor.GetComponentInParent<Canvas>();
            if (canvas == null) return;
            if (_panel == null)
            {
                _panel = UiFactory.CreatePanel(
                    canvas.GetComponent<RectTransform>(), "Tooltip",
                    new Color(0.07f, 0.07f, 0.10f, 0.96f));
                _panel.anchorMin = _panel.anchorMax =
                    new Vector2(0.5f, 0.5f);
                _panel.pivot = new Vector2(0.5f, 1f);
                _panel.GetComponent<Image>().raycastTarget = false;
                UiTheme.AddFrame(_panel, UiTheme.Gold);
                _text = UiFactory.CreateText(_panel, "TooltipText", "",
                    16, UiFactory.TextMain, TextAnchor.MiddleCenter);
                UiFactory.Stretch(_text.rectTransform);
                _text.rectTransform.offsetMin = new Vector2(12f, 4f);
                _text.rectTransform.offsetMax = new Vector2(-12f, -4f);
                _text.raycastTarget = false;
                _group = _panel.gameObject.AddComponent<CanvasGroup>();
                _group.blocksRaycasts = false;
            }
            _panel.SetParent(canvas.GetComponent<RectTransform>(), false);
            _panel.SetAsLastSibling();
            _text.text = text;
            float width = Mathf.Clamp(60f + text.Length * 14f, 170f, 420f);
            _panel.sizeDelta = new Vector2(width, 40f);
            // 앵커의 캔버스 좌표로 변환해 아래에 배치
            Vector3 world = anchor.TransformPoint(
                new Vector3(0f, -anchor.rect.height * 0.5f, 0f));
            Vector2 local;
            RectTransform canvasRt =
                canvas.GetComponent<RectTransform>();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                canvasRt,
                RectTransformUtility.WorldToScreenPoint(null, world),
                null, out local);
            local.x = Mathf.Clamp(local.x,
                -canvasRt.rect.width * 0.5f + width * 0.5f + 8f,
                canvasRt.rect.width * 0.5f - width * 0.5f - 8f);
            _panel.anchoredPosition = local + new Vector2(0f, -8f);
            _panel.gameObject.SetActive(true);
            _group.alpha = 0f;
            UiPolishRunner.Ensure(canvasRt)
                .StartCoroutine(FadeIn());
        }

        private static IEnumerator FadeIn()
        {
            float t = 0f;
            while (t < 0.18f && _panel != null &&
                   _panel.gameObject.activeSelf)
            {
                t += Time.unscaledDeltaTime;
                _group.alpha = Mathf.Clamp01(t / 0.18f);
                _panel.anchoredPosition +=
                    new Vector2(0f, Time.unscaledDeltaTime * 14f);
                yield return null;
            }
            if (_group != null) _group.alpha = 1f;
        }

        public static void Hide()
        {
            if (_panel != null) _panel.gameObject.SetActive(false);
        }
    }
}
