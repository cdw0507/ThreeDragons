using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 상업용 게임식 화면 전환 공용 시스템.
    /// 원칙: 화면이 뚝뚝 끊기지 않게 — 큰 화면 전환은 먹물 와이프,
    /// 모달/미니게임은 팝인(살짝 오버슈트), 닫기는 축소 페이드,
    /// 탭은 크로스페이드, 버튼은 눌림 펀치, 턴 종료는 월 배너.
    /// 전부 코드 구동 코루틴, 외부 패키지 없음. 시간은 unscaled라
    /// 일시정지/배속과 무관하게 일정합니다. 애니메이션 중 클릭은
    /// 와이프를 건너뛰고, 상태 변경(midpoint)은 반드시 한 번 실행됩니다.
    /// </summary>
    public static class UiTransitions
    {
        private static UiTransitionRunner _runner;
        private static bool _wiping;
        private static GameObject _banner;

        private static UiTransitionRunner Runner(Transform parent)
        {
            // 러너를 화면 루트 아래에 두면 그 화면이 비활성화될 때
            // "Coroutine couldn't be started because the game object
            // 'UiTransitionRunner' is inactive" 오류가 납니다.
            // 항상 활성 상태인 독립 호스트로 분리합니다.
            if (_runner != null)
            {
                if (!_runner.gameObject.activeSelf)
                    _runner.gameObject.SetActive(true);
                return _runner;
            }
            GameObject go = new GameObject("UiTransitionRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.SetActive(true);
            _runner = go.AddComponent<UiTransitionRunner>();
            return _runner;
        }

        /// <summary>같은 루트의 이전 전환을 멈추고 새 전환을 시작합니다
        /// (빠른 연타 시 오프셋/스케일이 밀리는 것 방지).</summary>
        private static void StartTracked(RectTransform root,
            IEnumerator routine)
        {
            UiAnimMark mark = root.GetComponent<UiAnimMark>();
            if (mark == null)
                mark = root.gameObject.AddComponent<UiAnimMark>();
            UiTransitionRunner runner = Runner(root);
            if (mark.Routine != null) runner.StopCoroutine(mark.Routine);
            mark.Routine = runner.StartCoroutine(routine);
        }

        private static CanvasGroup Group(GameObject go)
        {
            CanvasGroup g = go.GetComponent<CanvasGroup>();
            if (g == null) g = go.AddComponent<CanvasGroup>();
            return g;
        }

        // ---------- 이징 ----------
        public static float EaseOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - Mathf.Pow(1f - t, 3f);
        }

        public static float EaseInOutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t < 0.5f ? 4f * t * t * t
                : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
        }

        /// <summary>살짝 넘었다 돌아오는 팝 이징 (패널 팝인용).</summary>
        public static float EaseOutBack(float t)
        {
            t = Mathf.Clamp01(t);
            const float c = 1.70158f;
            float u = t - 1f;
            return 1f + (c + 1f) * u * u * u + c * u * u;
        }

        // ---------- 모달 팝인 / 닫기 ----------

        /// <summary>
        /// 패널 팝인: 0.92배+투명에서 오버슈트하며 제자리로.
        /// 현재 localScale(FitModal 축소 등)을 기준 크기로 존중합니다.
        /// </summary>
        public static void PopIn(RectTransform root, float duration = 0.32f)
        {
            if (root == null) return;
            StartTracked(root, PopInRoutine(root, duration));
        }

        private static IEnumerator PopInRoutine(RectTransform root,
            float duration)
        {
            Vector3 baseScale = root.localScale;
            CanvasGroup group = Group(root.gameObject);
            group.alpha = 0f;
            group.blocksRaycasts = false;
            float t = 0f;
            while (t < duration && root != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float s = Mathf.Lerp(0.92f, 1f, EaseOutBack(k));
                root.localScale = baseScale * s;
                group.alpha = EaseOutCubic(k);
                yield return null;
            }
            if (root != null)
            {
                root.localScale = baseScale;
                group.alpha = 1f;
                group.blocksRaycasts = true;
            }
        }

        /// <summary>페이드인만 (전체화면 패널 배경 등).</summary>
        public static void FadeIn(RectTransform root, float duration = 0.25f)
        {
            if (root == null) return;
            StartTracked(root, FadeRoutine(root, duration));
        }

        private static IEnumerator FadeRoutine(RectTransform root,
            float duration, float fromAlpha = 0f)
        {
            CanvasGroup group = Group(root.gameObject);
            group.alpha = fromAlpha;
            float t = 0f;
            while (t < duration && root != null)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(fromAlpha, 1f,
                    EaseOutCubic(t / duration));
                yield return null;
            }
            if (root != null) group.alpha = 1f;
        }

        /// <summary>
        /// 축소+페이드로 닫고 파괴. 콜백/정산은 호출부에서 먼저 끝낸 뒤
        /// 부르세요. 닫히는 동안 입력은 막히고, 다음 화면이 위에 떠도
        /// 자연스러운 크로스페이드가 됩니다.
        /// </summary>
        public static void PopOutAndDestroy(GameObject go,
            float duration = 0.18f)
        {
            if (go == null) return;
            if (go.GetComponent<UiClosingMark>() != null)
            {
                UnityEngine.Object.Destroy(go);
                return;
            }
            go.AddComponent<UiClosingMark>();
            RectTransform root = go.GetComponent<RectTransform>();
            if (root == null)
            {
                UnityEngine.Object.Destroy(go);
                return;
            }
            // 러너는 닫히는 오브젝트 밖에 둬서 파괴에 끊기지 않게 합니다.
            Runner(go.transform.parent).StartCoroutine(
                PopOutRoutine(root, duration));
        }

        private static IEnumerator PopOutRoutine(RectTransform root,
            float duration)
        {
            Vector3 baseScale = root.localScale;
            CanvasGroup group = Group(root.gameObject);
            group.blocksRaycasts = false;
            float startAlpha = group.alpha;
            float t = 0f;
            while (t < duration && root != null)
            {
                t += Time.unscaledDeltaTime;
                float k = EaseInOutCubic(t / duration);
                root.localScale = baseScale * Mathf.Lerp(1f, 0.94f, k);
                group.alpha = Mathf.Lerp(startAlpha, 0f, k);
                yield return null;
            }
            if (root != null)
                UnityEngine.Object.Destroy(root.gameObject);
        }

        // ---------- 탭/패널 슬라이드·크로스페이드 ----------

        private static void BaseOffsets(RectTransform root,
            out Vector2 baseMin, out Vector2 baseMax)
        {
            UiAnimMark mark = root.GetComponent<UiAnimMark>();
            if (mark != null && mark.HasBase)
            {
                baseMin = mark.BaseMin;
                baseMax = mark.BaseMax;
                return;
            }
            baseMin = root.offsetMin;
            baseMax = root.offsetMax;
            if (mark != null)
            {
                mark.BaseMin = baseMin;
                mark.BaseMax = baseMax;
                mark.HasBase = true;
            }
        }

        /// <summary>탭 전환: 들어오는 화면이 살짝 밀리며 페이드인.</summary>
        public static void TabIn(RectTransform root)
        {
            if (root == null) return;
            StartTracked(root, TabInRoutine(root));
        }

        private static IEnumerator TabInRoutine(RectTransform root)
        {
            CanvasGroup group = Group(root.gameObject);
            Vector2 baseMin, baseMax;
            BaseOffsets(root, out baseMin, out baseMax);
            const float duration = 0.28f;
            float t = 0f;
            while (t < duration && root != null)
            {
                t += Time.unscaledDeltaTime;
                float k = EaseOutCubic(t / duration);
                group.alpha = Mathf.Lerp(0.25f, 1f, k);
                float dx = Mathf.Lerp(36f, 0f, k);
                root.offsetMin = baseMin + new Vector2(dx, 0f);
                root.offsetMax = baseMax + new Vector2(dx, 0f);
                yield return null;
            }
            if (root != null)
            {
                group.alpha = 1f;
                root.offsetMin = baseMin;
                root.offsetMax = baseMax;
            }
        }

        /// <summary>오른쪽 패널 슬라이드인 (도시 상세 등).</summary>
        public static void SlideInFromRight(RectTransform root,
            float distance = 70f, float duration = 0.3f)
        {
            if (root == null) return;
            StartTracked(root,
                SlideRoutine(root, distance, duration));
        }

        private static IEnumerator SlideRoutine(RectTransform root,
            float distance, float duration)
        {
            CanvasGroup group = Group(root.gameObject);
            Vector2 baseMin, baseMax;
            BaseOffsets(root, out baseMin, out baseMax);
            float t = 0f;
            while (t < duration && root != null)
            {
                t += Time.unscaledDeltaTime;
                float k = EaseOutCubic(t / duration);
                group.alpha = Mathf.Lerp(0.3f, 1f, k);
                float dx = Mathf.Lerp(distance, 0f, k);
                root.offsetMin = baseMin + new Vector2(dx, 0f);
                root.offsetMax = baseMax + new Vector2(dx, 0f);
                yield return null;
            }
            if (root != null)
            {
                group.alpha = 1f;
                root.offsetMin = baseMin;
                root.offsetMax = baseMax;
            }
        }

        /// <summary>내용 교체 페이드 (장수 상세 등, 패널 자체는 유지).</summary>
        public static void ContentFade(RectTransform root)
        {
            if (root == null) return;
            StartTracked(root, FadeRoutine(root, 0.22f, 0.3f));
        }

        // ---------- 버튼 펀치 ----------

        /// <summary>버튼 눌림 피드백: 눌렸다 튕겨 돌아옵니다.</summary>
        public static void Punch(RectTransform root)
        {
            if (root == null) return;
            if (root.GetComponent<UiPunchMark>() != null) return;
            root.gameObject.AddComponent<UiPunchMark>();
            Runner(root).StartCoroutine(PunchRoutine(root));
        }

        private static IEnumerator PunchRoutine(RectTransform root)
        {
            Vector3 baseScale = root.localScale;
            const float duration = 0.2f;
            float t = 0f;
            while (t < duration && root != null)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                // 1 -> 0.93 -> 1.03 -> 1
                float s = k < 0.35f
                    ? Mathf.Lerp(1f, 0.93f, EaseOutCubic(k / 0.35f))
                    : Mathf.Lerp(0.93f, 1f,
                        EaseOutBack((k - 0.35f) / 0.65f));
                root.localScale = baseScale * s;
                yield return null;
            }
            if (root != null)
            {
                root.localScale = baseScale;
                UiPunchMark mark = root.GetComponent<UiPunchMark>();
                if (mark != null)
                    UnityEngine.Object.Destroy(mark);
            }
        }

        // ---------- 먹물 와이프 (큰 화면 전환) ----------

        private static Sprite _inkSprite;

        /// <summary>먹물 붓질 텍스처: 왼쪽 진하고 오른쪽 가장자리가 번짐.</summary>
        private static Sprite InkSprite()
        {
            if (_inkSprite != null) return _inkSprite;
            const int w = 512, h = 256;
            Texture2D tex = new Texture2D(w, h);
            tex.filterMode = FilterMode.Bilinear;
            var rng = new System.Random(7);
            float[] rowNoise = new float[h];
            for (int y = 0; y < h; y++)
                rowNoise[y] = (float)rng.NextDouble();
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fx = x / (float)w;
                // 오른쪽 18% 구간에서 붓 가장자리처럼 흩어짐
                float edge = 0.82f + (rowNoise[y] - 0.5f) * 0.10f;
                float a = fx < edge ? 1f
                    : Mathf.Clamp01(1f - (fx - edge) / 0.16f);
                float shade = 0.05f + 0.05f * rowNoise[y] *
                    Mathf.Sin(fx * 22f + rowNoise[y] * 6f);
                tex.SetPixel(x, y,
                    new Color(shade, shade, shade + 0.02f, a));
            }
            tex.Apply();
            _inkSprite = Sprite.Create(tex, new Rect(0, 0, w, h),
                new Vector2(0.5f, 0.5f));
            return _inkSprite;
        }

        /// <summary>
        /// 먹물 와이프: 먹이 왼쪽에서 덮고(midpoint에서 화면 교체)
        /// 오른쪽으로 빠져나갑니다. 도중 클릭하면 건너뜁니다.
        /// 이미 와이프 중이면 애니메이션 없이 midpoint만 실행해
        /// 빠른 연타에도 상태가 꼬이지 않습니다.
        /// </summary>
        public static void Wipe(RectTransform parent, Action midpoint,
            float duration = 0.55f)
        {
            if (parent == null || _wiping)
            {
                if (midpoint != null) midpoint();
                return;
            }
            _wiping = true;
            if (ThreeDragons.Core.SoundManager.Instance != null)
                ThreeDragons.Core.SoundManager.Instance.PlaySfx("whoosh");
            Runner(parent).StartCoroutine(
                WipeRoutine(parent, midpoint, duration));
        }

        private static IEnumerator WipeRoutine(RectTransform parent,
            Action midpoint, float duration)
        {
            // 오버레이: 입력 차단 + 클릭 스킵
            GameObject overlayGo = new GameObject("InkWipe",
                typeof(RectTransform));
            overlayGo.transform.SetParent(parent, false);
            RectTransform overlay =
                overlayGo.GetComponent<RectTransform>();
            UiFactory.Stretch(overlay);
            Image blocker = overlayGo.AddComponent<Image>();
            blocker.color = new Color(0f, 0f, 0f, 0f);
            blocker.raycastTarget = true;
            UiWipeSkip skip = overlayGo.AddComponent<UiWipeSkip>();

            // 먹 패널 2겹 (뒤쪽은 옅고 늦게 따라옴)
            RectTransform[] panels = new RectTransform[2];
            float[] delays = { 0f, 0.07f };
            for (int i = 0; i < 2; i++)
            {
                GameObject p = new GameObject("Ink_" + i,
                    typeof(RectTransform));
                p.transform.SetParent(overlay, false);
                RectTransform rt = p.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.offsetMin = new Vector2(-260f, -40f);
                rt.offsetMax = new Vector2(260f, 40f);
                Image img = p.AddComponent<Image>();
                img.sprite = InkSprite();
                img.color = i == 0
                    ? Color.white
                    : new Color(0.55f, 0.48f, 0.38f, 0.55f);
                img.raycastTarget = false;
                panels[i] = rt;
            }
            // 금색 붓끝 선
            GameObject lineGo = new GameObject("GoldEdge",
                typeof(RectTransform));
            lineGo.transform.SetParent(overlay, false);
            RectTransform line = lineGo.GetComponent<RectTransform>();
            line.anchorMin = new Vector2(0.5f, 0f);
            line.anchorMax = new Vector2(0.5f, 1f);
            line.pivot = new Vector2(0.5f, 0.5f);
            line.sizeDelta = new Vector2(5f, 80f);
            Image lineImg = lineGo.AddComponent<Image>();
            lineImg.color = new Color(0.85f, 0.65f, 0.25f, 0.9f);
            lineImg.raycastTarget = false;

            float width = parent.rect.width > 0f
                ? parent.rect.width : 1280f;
            float travel = width + 560f;
            float half = duration * 0.5f;
            bool swapped = false;

            // 1단계: 덮기
            float t = 0f;
            while (t < half)
            {
                if (skip.Skipped) break;
                t += Time.unscaledDeltaTime;
                PlaceWipe(panels, delays, line, travel,
                    EaseInOutCubic(t / half));
                yield return null;
            }
            PlaceWipe(panels, delays, line, travel, 1f);
            if (!swapped)
            {
                swapped = true;
                if (midpoint != null) midpoint();
            }
            // 교체된 화면이 한 프레임 그려지게 양보
            yield return null;

            // 2단계: 빠져나가기 (스킵이면 즉시)
            t = 0f;
            while (t < half && !skip.Skipped)
            {
                t += Time.unscaledDeltaTime;
                PlaceWipe(panels, delays, line, travel,
                    1f + EaseInOutCubic(t / half));
                yield return null;
            }

            UnityEngine.Object.Destroy(overlayGo);
            _wiping = false;
        }

        /// <summary>progress 0=왼쪽 밖, 1=덮음, 2=오른쪽 밖.</summary>
        private static void PlaceWipe(RectTransform[] panels,
            float[] delays, RectTransform line, float travel,
            float progress)
        {
            for (int i = 0; i < panels.Length; i++)
            {
                if (panels[i] == null) continue;
                float p = Mathf.Clamp01(progress - delays[i]);
                if (progress > 1f)
                    p = 1f + Mathf.Clamp01(progress - 1f - delays[i]);
                float x = Mathf.Lerp(-travel, travel, p * 0.5f);
                panels[i].anchoredPosition = new Vector2(x, 0f);
            }
            if (line != null)
            {
                float x = Mathf.Lerp(-travel, travel,
                    Mathf.Clamp01(progress * 0.5f));
                // 덮인 순간에는 금선이 오른쪽 가장자리에 머뭅니다.
                line.anchoredPosition = new Vector2(
                    x + travel * 0.42f, 0f);
                line.gameObject.SetActive(progress < 1.85f);
            }
        }

        // ---------- 턴 종료 월 배너 ----------

        /// <summary>
        /// 턴 종료 배너: 먹 붓질 띠가 가운데로 미끄러져 들어와
        /// "190년 2월"을 보여주고 빠져나갑니다. 입력은 막지 않습니다.
        /// </summary>
        public static void MonthBanner(RectTransform parent, string text)
        {
            if (parent == null) return;
            if (_banner != null)
                UnityEngine.Object.Destroy(_banner);
            Runner(parent).StartCoroutine(
                MonthBannerRoutine(parent, text));
        }

        private static IEnumerator MonthBannerRoutine(
            RectTransform parent, string text)
        {
            GameObject go = new GameObject("MonthBanner",
                typeof(RectTransform));
            _banner = go;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(860f, 120f);

            Image band = go.AddComponent<Image>();
            band.sprite = InkSprite();
            band.color = new Color(0.9f, 0.9f, 0.92f, 0.92f);
            band.raycastTarget = false;

            // 위아래 금선
            for (int i = 0; i < 2; i++)
            {
                RectTransform gold = UiFactory.CreatePanel(rt,
                    "GoldLine_" + i,
                    new Color(0.85f, 0.65f, 0.25f, 0.95f));
                gold.anchorMin = new Vector2(0.08f, i == 0 ? 1f : 0f);
                gold.anchorMax = new Vector2(0.92f, i == 0 ? 1f : 0f);
                gold.pivot = new Vector2(0.5f, i == 0 ? 1f : 0f);
                gold.anchoredPosition =
                    new Vector2(0f, i == 0 ? -14f : 14f);
                gold.sizeDelta = new Vector2(0f, 3f);
                gold.GetComponent<Image>().raycastTarget = false;
            }

            Text label = UiFactory.CreateText(rt, "MonthText", text,
                44, new Color(0.98f, 0.90f, 0.70f),
                TextAnchor.MiddleCenter);
            label.fontStyle = FontStyle.Bold;
            UiFactory.Stretch(label.rectTransform);
            label.raycastTarget = false;

            CanvasGroup group = Group(go);
            float width = parent.rect.width > 0f
                ? parent.rect.width : 1280f;
            float from = -(width * 0.5f + 500f);
            float to = width * 0.5f + 500f;

            // 진입 0.35 -> 머무름 0.75 -> 퇴장 0.35
            float t = 0f;
            while (t < 0.35f && go != null)
            {
                t += Time.unscaledDeltaTime;
                float k = EaseOutCubic(t / 0.35f);
                rt.anchoredPosition =
                    new Vector2(Mathf.Lerp(from, 0f, k), 60f);
                group.alpha = k;
                yield return null;
            }
            if (go == null) yield break;
            rt.anchoredPosition = new Vector2(0f, 60f);
            group.alpha = 1f;
            t = 0f;
            while (t < 0.75f && go != null)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            t = 0f;
            while (t < 0.35f && go != null)
            {
                t += Time.unscaledDeltaTime;
                float k = EaseInOutCubic(t / 0.35f);
                rt.anchoredPosition =
                    new Vector2(Mathf.Lerp(0f, to, k), 60f);
                group.alpha = 1f - k * 0.6f;
                yield return null;
            }
            if (go != null)
            {
                if (_banner == go) _banner = null;
                UnityEngine.Object.Destroy(go);
            }
        }
    }

    /// <summary>코루틴 실행 전용 (정적 API가 빌려 씁니다).</summary>
    public class UiTransitionRunner : MonoBehaviour
    {
    }

    /// <summary>루트별 전환 추적 (중복 실행/기준값 보관).</summary>
    public class UiAnimMark : MonoBehaviour
    {
        public Coroutine Routine;
        public bool HasBase;
        public Vector2 BaseMin;
        public Vector2 BaseMax;
    }

    /// <summary>닫기 애니메이션 중복 방지 표시.</summary>
    public class UiClosingMark : MonoBehaviour
    {
    }

    /// <summary>버튼 펀치 중복 방지 표시.</summary>
    public class UiPunchMark : MonoBehaviour
    {
    }

    /// <summary>와이프 도중 클릭하면 건너뜁니다.</summary>
    public class UiWipeSkip : MonoBehaviour, IPointerDownHandler
    {
        public bool Skipped { get; private set; }

        public void OnPointerDown(PointerEventData eventData)
        {
            Skipped = true;
        }
    }
}
