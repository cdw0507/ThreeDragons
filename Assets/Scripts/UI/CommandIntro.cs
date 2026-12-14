using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>명령 종류별 인트로 연출 구분.</summary>
    public enum CommandKind
    {
        None, Nation, War, Diplomacy, Recruit, Management,
        Cultivate, Commerce, Security, Search, Train, Spy,
        Market, Tavern, Yabawi, Residence,
    }

    /// <summary>
    /// 명령을 선택했을 때 패널이 펼쳐지는 고유 인트로 애니메이션.
    /// 상업용 게임처럼 명령마다 상징 그림이 각자의 움직임으로 등장합니다:
    /// 전쟁은 깃발이 펼쳐지고 북이 울리고, 외교는 서신이 떨어져 인장이
    /// 찍히고, 등용은 카드가 뒤집히고, 개간은 벼가 자라고, 상업은
    /// 엽전이 쏟아지고, 치안은 방패가 떨어져 성문이 닫히고, 탐색은
    /// 돋보기가 훑고 전구가 점멸하고, 훈련은 군기가 휘날리고, 첩보는
    /// 눈이 깜빡이며 그림자가 스치고, 시장/주점은 간판이 흔들리고
    /// 술잔이 부딪히고, 내정·병종은 성문이 열리며 병종이 행진합니다.
    ///
    /// 0.4~0.8초, 클릭하면 즉시 건너뜁니다. 오버레이는 인트로 동안만
    /// 입력을 받고 끝나면 사라지므로 패스/뒤로/로직을 방해하지 않습니다.
    /// 같은 명령 패널이 새로고침으로 다시 열릴 때는 짧은 시간 안에
    /// 반복 재생하지 않습니다.
    /// </summary>
    public static class CommandIntro
    {
        private static CommandKind _lastKind = CommandKind.None;
        private static float _lastAt = -10f;
        private static GameObject _current;

        public static void Play(RectTransform panelRoot, CommandKind kind)
        {
            if (panelRoot == null || kind == CommandKind.None) return;
            float now = Time.unscaledTime;
            // 등용/외교처럼 행동 후 패널을 다시 여는 새로고침에서
            // 인트로가 매번 반복되지 않게 합니다.
            if (kind == _lastKind && now - _lastAt < 2.5f) return;
            _lastKind = kind;
            _lastAt = now;
            if (_current != null)
                UnityEngine.Object.Destroy(_current);
            CommandIntroRunner runner = Runner();
            runner.StartCoroutine(Routine(panelRoot, kind));
        }

        private static CommandIntroRunner _runner;

        private static CommandIntroRunner Runner()
        {
            if (_runner != null)
            {
                if (!_runner.gameObject.activeSelf)
                    _runner.gameObject.SetActive(true);
                return _runner;
            }
            GameObject go = new GameObject("CommandIntroRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.SetActive(true);
            _runner = go.AddComponent<CommandIntroRunner>();
            return _runner;
        }

        private static MenuIcon IconFor(CommandKind kind)
        {
            switch (kind)
            {
                case CommandKind.Nation: return MenuIcon.Nation;
                case CommandKind.War: return MenuIcon.War;
                case CommandKind.Diplomacy: return MenuIcon.Diplomacy;
                case CommandKind.Recruit: return MenuIcon.Recruit;
                case CommandKind.Management: return MenuIcon.Management;
                case CommandKind.Cultivate: return MenuIcon.Cultivate;
                case CommandKind.Commerce: return MenuIcon.Commerce;
                case CommandKind.Security: return MenuIcon.Security;
                case CommandKind.Search: return MenuIcon.Search;
                case CommandKind.Train: return MenuIcon.Train;
                case CommandKind.Spy: return MenuIcon.Spy;
                case CommandKind.Market: return MenuIcon.Market;
                case CommandKind.Tavern: return MenuIcon.Tavern;
                case CommandKind.Yabawi: return MenuIcon.Yabawi;
                case CommandKind.Residence: return MenuIcon.Residence;
                default: return MenuIcon.Nation;
            }
        }

        private static string SoundFor(CommandKind kind)
        {
            switch (kind)
            {
                case CommandKind.War: return "drum";
                case CommandKind.Nation: return "drum";
                case CommandKind.Diplomacy: return "seal";
                case CommandKind.Recruit: return "recruit";
                case CommandKind.Commerce: return "coin";
                case CommandKind.Market: return "coin";
                case CommandKind.Security: return "clunk";
                case CommandKind.Management: return "march";
                case CommandKind.Tavern: return "chime";
                case CommandKind.Residence: return "chime";
                case CommandKind.Cultivate: return "splash";
                default: return "whoosh";
            }
        }

        private static Color AccentFor(CommandKind kind)
        {
            switch (kind)
            {
                case CommandKind.War:
                    return new Color(0.85f, 0.32f, 0.22f);
                case CommandKind.Cultivate:
                    return new Color(0.45f, 0.80f, 0.38f);
                case CommandKind.Commerce:
                case CommandKind.Market:
                    return new Color(0.95f, 0.75f, 0.30f);
                case CommandKind.Spy:
                    return new Color(0.55f, 0.45f, 0.85f);
                case CommandKind.Search:
                    return new Color(0.45f, 0.80f, 0.95f);
                default:
                    return new Color(0.92f, 0.70f, 0.28f);
            }
        }

        private static Image MakeImage(RectTransform parent, string name,
            Sprite sprite, Vector2 pos, Vector2 size, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static IEnumerator Routine(RectTransform panelRoot,
            CommandKind kind)
        {
            // 오버레이: 클릭 스킵 + 인트로 동안 입력 차단
            GameObject overlayGo = new GameObject("CommandIntro",
                typeof(RectTransform));
            _current = overlayGo;
            overlayGo.transform.SetParent(panelRoot, false);
            RectTransform overlay =
                overlayGo.GetComponent<RectTransform>();
            UiFactory.Stretch(overlay);
            Image blocker = overlayGo.AddComponent<Image>();
            blocker.color = new Color(0f, 0f, 0f, 0.28f);
            blocker.raycastTarget = true;
            UiWipeSkip skip = overlayGo.AddComponent<UiWipeSkip>();

            Color accent = AccentFor(kind);
            // 뒤 글로우
            Image glow = MakeImage(overlay, "Glow",
                MinigameFx.GlowSprite(), Vector2.zero,
                new Vector2(560f, 560f),
                new Color(accent.r, accent.g, accent.b, 0.55f));
            // 상징 아이콘 (메인)
            Image emblem = MakeImage(overlay, "Emblem",
                MenuIcons.Get(IconFor(kind)), Vector2.zero,
                new Vector2(230f, 230f), Color.white);
            RectTransform ert = emblem.rectTransform;

            // 보조 소품 (명령별)
            Image prop = null;      // 인장/두 번째 술잔/돋보기 빛 등
            Image gateL = null, gateR = null; // 성문
            Image[] bulbs = null;   // 탐색 전구
            Image[] marchers = null; // 내정 행진 병종
            if (kind == CommandKind.Diplomacy)
                prop = MakeImage(overlay, "Seal",
                    MinigameFx.DiamondSprite(),
                    new Vector2(95f, -85f), new Vector2(90f, 90f),
                    new Color(0.80f, 0.22f, 0.16f, 0f));
            else if (kind == CommandKind.Tavern)
                prop = MakeImage(overlay, "Cup2",
                    MinigameFx.CupSprite(),
                    new Vector2(190f, 30f), new Vector2(150f, 150f),
                    Color.white);
            else if (kind == CommandKind.Security ||
                     kind == CommandKind.Management)
            {
                Color gate = new Color(0.16f, 0.13f, 0.10f, 0.92f);
                gateL = MakeImage(overlay, "GateL", null,
                    new Vector2(-420f, 0f), new Vector2(420f, 520f),
                    gate);
                gateR = MakeImage(overlay, "GateR", null,
                    new Vector2(420f, 0f), new Vector2(420f, 520f),
                    gate);
                // 문이 아이콘 뒤에 오도록 순서 조정
                gateL.rectTransform.SetSiblingIndex(1);
                gateR.rectTransform.SetSiblingIndex(2);
            }
            if (kind == CommandKind.Search)
            {
                bulbs = new Image[14];
                for (int i = 0; i < bulbs.Length; i++)
                {
                    float ang = i / (float)bulbs.Length *
                        Mathf.PI * 2f;
                    bulbs[i] = MakeImage(overlay, "Bulb_" + i,
                        MinigameFx.GlowSprite(),
                        new Vector2(Mathf.Cos(ang) * 190f,
                            Mathf.Sin(ang) * 190f),
                        new Vector2(44f, 44f),
                        new Color(1f, 0.85f, 0.4f, 0.2f));
                }
            }
            if (kind == CommandKind.Management)
            {
                MenuIcon[] units = { MenuIcon.Conscript,
                    MenuIcon.Train, MenuIcon.Security,
                    MenuIcon.War, MenuIcon.Develop };
                marchers = new Image[units.Length];
                for (int i = 0; i < units.Length; i++)
                    marchers[i] = MakeImage(overlay, "Unit_" + i,
                        MenuIcons.Get(units[i]),
                        new Vector2(-520f - i * 120f, -190f),
                        new Vector2(92f, 92f), Color.white);
            }

            if (ThreeDragons.Core.SoundManager.Instance != null)
                ThreeDragons.Core.SoundManager.Instance
                    .PlaySfx(SoundFor(kind));
            // 명령별 파티클 한 번
            if (kind == CommandKind.Commerce ||
                kind == CommandKind.Market)
                MinigameFx.CoinRain(overlay, 22);
            else if (kind == CommandKind.Cultivate)
                MinigameFx.Splash(overlay, new Vector2(0f, -110f),
                    new Color(0.5f, 0.85f, 0.4f), true);
            else if (kind == CommandKind.War ||
                     kind == CommandKind.Recruit)
                MinigameFx.Burst(overlay, Vector2.zero, accent, 20, 300f);

            const float duration = 0.72f;
            float t = 0f;
            bool stamped = false;
            while (t < duration && overlayGo != null && !skip.Skipped)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / duration);
                float ease = UiTransitions.EaseOutCubic(k);
                // 공통: 마지막 25% 페이드아웃
                float alpha = k < 0.75f ? 1f
                    : 1f - (k - 0.75f) / 0.25f;
                blocker.color = new Color(0f, 0f, 0f, 0.28f * alpha);
                Color ec = Color.white; ec.a = alpha;
                emblem.color = ec;
                Color gc = glow.color; gc.a = 0.55f * alpha;
                glow.color = gc;
                glow.rectTransform.localScale =
                    Vector3.one * (0.7f + 0.5f * ease);

                Vector2 pos = Vector2.zero;
                Vector3 scale = Vector3.one;
                float rot = 0f;
                switch (kind)
                {
                    case CommandKind.War:
                    case CommandKind.Nation:
                        // 깃발이 가로로 펼쳐지며 줌인 + 북 진동
                        scale = new Vector3(
                            Mathf.Lerp(0.08f, 1f, ease),
                            Mathf.Lerp(0.7f, 1.12f, ease), 1f);
                        pos.x = Mathf.Sin(k * 40f) * 4f * (1f - k);
                        break;
                    case CommandKind.Diplomacy:
                        // 서신이 위에서 떨어져 기울어지며 안착
                        pos.y = Mathf.Lerp(300f, 0f,
                            UiTransitions.EaseOutBack(k));
                        rot = Mathf.Lerp(-14f, 0f, ease);
                        if (prop != null)
                        {
                            float sk = Mathf.Clamp01(
                                (k - 0.55f) / 0.18f);
                            float ss = Mathf.Lerp(2.4f, 1f,
                                UiTransitions.EaseOutCubic(sk));
                            prop.rectTransform.localScale =
                                Vector3.one * ss;
                            Color pc = prop.color;
                            pc.a = sk * alpha;
                            prop.color = pc;
                            if (sk >= 1f && !stamped)
                            {
                                stamped = true;
                                MinigameFx.RingPulse(overlay,
                                    new Vector2(95f, -85f),
                                    new Color(0.85f, 0.3f, 0.2f),
                                    130f);
                            }
                        }
                        break;
                    case CommandKind.Recruit:
                        // 초상화 카드 뒤집힘
                        scale = new Vector3(
                            Mathf.Abs(Mathf.Cos(k * Mathf.PI * 1.5f)) *
                                0.95f + 0.05f,
                            Mathf.Lerp(0.85f, 1.1f, ease), 1f);
                        break;
                    case CommandKind.Cultivate:
                        // 벼가 아래에서 자라남
                        pos.y = Mathf.Lerp(-240f, 0f, ease);
                        scale = Vector3.one *
                            Mathf.Lerp(0.4f, 1.1f, ease);
                        rot = Mathf.Sin(k * 9f) * 5f * (1f - k);
                        break;
                    case CommandKind.Commerce:
                    case CommandKind.Market:
                        // 저울/간판 흔들림
                        rot = Mathf.Sin(k * Mathf.PI * 3f) *
                            13f * (1f - k);
                        pos.y = Mathf.Abs(Mathf.Sin(k * Mathf.PI)) *
                            26f;
                        scale = Vector3.one *
                            Mathf.Lerp(0.6f, 1.08f, ease);
                        break;
                    case CommandKind.Security:
                        // 방패가 떨어져 착지, 성문 닫힘
                        pos.y = Mathf.Lerp(340f, 0f,
                            UiTransitions.EaseOutBack(
                                Mathf.Clamp01(k * 1.5f)));
                        if (gateL != null)
                        {
                            float gx = Mathf.Lerp(560f, 215f, ease);
                            gateL.rectTransform.anchoredPosition =
                                new Vector2(-gx, 0f);
                            gateR.rectTransform.anchoredPosition =
                                new Vector2(gx, 0f);
                            Color gc2 = gateL.color;
                            gc2.a = 0.92f * alpha;
                            gateL.color = gc2;
                            gateR.color = gc2;
                        }
                        break;
                    case CommandKind.Management:
                        // 성문이 열리고 병종 행진
                        scale = Vector3.one *
                            Mathf.Lerp(0.5f, 1.05f, ease);
                        if (gateL != null)
                        {
                            float gx = Mathf.Lerp(215f, 560f, ease);
                            gateL.rectTransform.anchoredPosition =
                                new Vector2(-gx, 0f);
                            gateR.rectTransform.anchoredPosition =
                                new Vector2(gx, 0f);
                            Color gc2 = gateL.color;
                            gc2.a = 0.92f * alpha;
                            gateL.color = gc2;
                            gateR.color = gc2;
                        }
                        if (marchers != null)
                            for (int i = 0; i < marchers.Length; i++)
                            {
                                float mx = Mathf.Lerp(-620f,
                                    620f, ease) - i * 120f;
                                float bob = Mathf.Abs(Mathf.Sin(
                                    k * 22f + i)) * 14f;
                                marchers[i].rectTransform
                                    .anchoredPosition =
                                    new Vector2(mx, -190f + bob);
                                Color mc = Color.white;
                                mc.a = alpha;
                                marchers[i].color = mc;
                            }
                        break;
                    case CommandKind.Search:
                        // 돋보기가 좌우로 훑음 + 전구 점멸
                        pos.x = Mathf.Sin(k * Mathf.PI * 2f) * 190f;
                        pos.y = Mathf.Cos(k * Mathf.PI * 2f) * 60f;
                        rot = Mathf.Sin(k * Mathf.PI * 2f) * 18f;
                        scale = Vector3.one * 0.95f;
                        if (bulbs != null)
                            for (int i = 0; i < bulbs.Length; i++)
                            {
                                bool on = ((int)(t * 9f) + i) % 2 == 0;
                                Color bc = bulbs[i].color;
                                bc.a = (on ? 0.95f : 0.15f) * alpha;
                                bulbs[i].color = bc;
                            }
                        break;
                    case CommandKind.Train:
                        // 군기 휘날림
                        rot = Mathf.Sin(k * Mathf.PI * 4f) *
                            16f * (1f - k * 0.5f);
                        scale = new Vector3(
                            1f + Mathf.Sin(k * Mathf.PI * 4f) * 0.10f,
                            1.08f, 1f);
                        break;
                    case CommandKind.Spy:
                        // 눈 깜빡임 + 그림자 스윕
                        float blink = k < 0.45f
                            ? 1f - Mathf.Sin(k / 0.45f * Mathf.PI)
                            : 1f;
                        scale = new Vector3(1.1f,
                            Mathf.Max(0.08f, blink) * 1.1f, 1f);
                        pos.x = Mathf.Lerp(-160f, 0f, ease);
                        blocker.color = new Color(0.05f, 0.03f,
                            0.10f, 0.45f * alpha);
                        break;
                    case CommandKind.Tavern:
                        // 술잔 부딪힘
                        pos.x = Mathf.Lerp(-190f, -70f, ease);
                        rot = Mathf.Lerp(0f, 16f, ease);
                        if (prop != null)
                        {
                            prop.rectTransform.anchoredPosition =
                                new Vector2(
                                    Mathf.Lerp(230f, 80f, ease), 30f);
                            prop.rectTransform.localRotation =
                                Quaternion.Euler(0f, 0f,
                                    Mathf.Lerp(0f, -16f, ease));
                            Color pc = Color.white; pc.a = alpha;
                            prop.color = pc;
                            if (k > 0.8f && !stamped)
                            {
                                stamped = true;
                                MinigameFx.Burst(overlay,
                                    new Vector2(0f, 90f),
                                    new Color(1f, 0.85f, 0.4f),
                                    12, 180f);
                            }
                        }
                        break;
                    case CommandKind.Yabawi:
                        // 잔 셔플
                        pos.x = Mathf.Sin(k * Mathf.PI * 3f) * 170f;
                        pos.y = Mathf.Abs(Mathf.Cos(
                            k * Mathf.PI * 3f)) * 40f;
                        break;
                    case CommandKind.Residence:
                        // 자택 등불이 좌우로 흔들리며 문이 열리는 느낌
                        rot = Mathf.Sin(k * Mathf.PI * 3f) * 10f *
                            (1f - k * 0.45f);
                        pos.y = Mathf.Lerp(-90f, 0f, ease);
                        scale = new Vector3(
                            Mathf.Lerp(0.25f, 1.08f, ease),
                            Mathf.Lerp(0.85f, 1.08f, ease), 1f);
                        break;
                    default:
                        scale = Vector3.one * Mathf.Lerp(0.6f, 1.05f,
                            UiTransitions.EaseOutBack(k));
                        break;
                }
                ert.anchoredPosition = pos;
                ert.localScale = scale;
                ert.localRotation = Quaternion.Euler(0f, 0f, rot);
                yield return null;
            }
            if (overlayGo != null)
            {
                if (_current == overlayGo) _current = null;
                UnityEngine.Object.Destroy(overlayGo);
            }
        }
    }

    /// <summary>인트로 코루틴 실행 전용 호스트.</summary>
    public class CommandIntroRunner : MonoBehaviour
    {
    }
}
