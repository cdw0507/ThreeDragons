using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>대사 한 줄. 장수 또는 일반 여성(가상 초상화) 화자.</summary>
    public class DialogueLine
    {
        public Officer Speaker;
        public string SpeakerName;
        public string Text;
        public CommonWomanProfile Woman; // 일반 여성 화자일 때
        public string VirtualPortraitId; // 일반 남성 손님 등 가상 초상화 id

        public DialogueLine(Officer speaker, string text)
        {
            Speaker = speaker;
            SpeakerName = speaker != null ? L.Name(speaker) : "";
            Text = text ?? "";
        }

        public DialogueLine(string name, string text,
            CommonWomanProfile woman)
        {
            SpeakerName = name ?? "";
            Text = text ?? "";
            Woman = woman;
        }

        public DialogueLine(string name, string text,
            string virtualPortraitId)
        {
            SpeakerName = name ?? "";
            Text = text ?? "";
            VirtualPortraitId = virtualPortraitId;
        }
    }

    /// <summary>
    /// 상황별 대사 풀. 같은 상황을 반복해도 질리지 않게 순환하고,
    /// 화자의 가장 높은 능력치로 말투를 바꿉니다.
    /// </summary>
    public static class DialogueLines
    {
        private static readonly Dictionary<string, int> _rotation =
            new Dictionary<string, int>();

        private static readonly Dictionary<string, string[]> Pools =
            new Dictionary<string, string[]>
        {
            { "battle_start", new[] {
                "전군, 진형을 갖춰라. 오늘 이 성을 넘는다!",
                "북소리가 울린다. 물러설 곳은 없다!",
                "적의 깃발이 보인다. 전열을 정비하라!" } },
            { "battle_defend", new[] {
                "성벽을 사수하라. 한 걸음도 내주지 마라!",
                "적이 온다. 궁병, 화살을 아끼지 마라!",
                "이 성이 무너지면 뒤가 없다. 버텨라!" } },
            { "duel_challenge", new[] {
                "나와 일대일로 겨루자! 겁나면 물러가라!",
                "이름 있는 장수라면 나와 승부를 가리자!",
                "내 창끝이 너를 가리킨다. 받아라!" } },
            { "duel_refuse", new[] {
                "흥, 용맹만으로는 전쟁에서 이기지 못한다.",
                "일기토에 응할 이유가 없다. 진형으로 상대하겠다.",
                "도발에 넘어갈 내가 아니다." } },
            { "duel_accept", new[] {
                "좋다! 그 도전, 받아주마!",
                "호오, 간이 크구나. 나와라!",
                "일대일이라… 바라던 바다!" } },
            { "battle_win", new[] {
                "승리다! 전군, 함성을 올려라!",
                "적은 물러갔다. 이 땅은 우리 것이다!",
                "잘 싸웠다. 부상자를 돌보고 전과를 정리하라." } },
            { "battle_lose", new[] {
                "큭… 오늘은 물러선다. 다음에 갚아주마!",
                "전열을 수습해 후퇴하라. 무리하지 마라!",
                "패배를 인정한다. 그러나 전쟁은 끝나지 않았다." } },
            { "slot", new[] {
                "탐색을 시작한다. 행운이 따르길… 레버를 당겨라!",
                "이 고장에서 뭔가 찾을 수 있을 것 같군.",
                "자, 오늘의 운세를 시험해 보자!" } },
            { "roulette", new[] {
                "상인들의 돈이 오가는 곳이지. 구슬아, 제발!",
                "상업은 흐름을 읽는 자의 것. 돌려라!",
                "오늘 장사는 대박일 것 같은 예감이 든다." } },
            { "training", new[] {
                "훈련을 게을리하면 전장에서 죽는다. 다시!",
                "병사들의 눈빛이 달라지고 있다. 계속하라!",
                "기초가 튼튼해야 진형이 무너지지 않는다." } },
            { "security", new[] {
                "도적 떼가 몰려온다. 성문을 지켜라!",
                "백성의 안녕이 곧 나라의 힘이다. 막아라!",
                "치안이 무너지면 민심도 무너진다. 버텨라!" } },
            { "farm", new[] {
                "땅은 거짓말을 하지 않는다. 씨를 뿌리자.",
                "올해 농사가 풍년이면 군량 걱정은 없겠지.",
                "개간은 나라의 뿌리다. 서둘러라." } },
            { "develop", new[] {
                "도시를 키우는 것도 색을 맞추듯 순서가 있지.",
                "길과 시장과 창고, 제자리에 놓아야 도시가 산다.",
                "개발은 백성의 삶을 풍요롭게 하는 일이다." } },
            { "conscript", new[] {
                "병사를 모아라! 나라를 지킬 힘이 필요하다.",
                "젊은이들이여, 창을 들고 앞으로!",
                "징병은 민심을 헤아리며 해야 한다. 서둘러라." } },
            { "spy", new[] {
                "조용히… 적의 사정을 알아내야 한다.",
                "첩보가 전쟁의 절반이다. 신중하게 움직여라.",
                "정보 하나가 만 명의 병사와 맞먹는다." } },
            { "tavern", new[] {
                "주점에서는 돈보다 소문이 더 빨리 돈다지.",
                "한 판 어때? 오늘은 운이 좋을 것 같군.",
                "술잔을 기울이며 정보를 모으는 것도 일이지." } },
            { "shell", new[] {
                "눈을 크게 뜨고 봐라. 공은 어디에 있을까?",
                "야바위는 눈썰미 싸움이지. 속지 마라!",
                "잔이 움직인다… 집중해라!" } },
            { "recruit_success", new[] {
                "주군을 모시게 되어 영광입니다. 충성을 다하겠습니다!",
                "저를 알아봐 주셨으니, 이 한 몸 바치겠습니다!",
                "좋습니다. 함께 천하를 도모합시다!" } },
            { "recruit_fail", new[] {
                "아직은 때가 아닙니다. 인연이 닿으면 다시 뵙지요.",
                "제 뜻은 따로 있습니다. 양해해 주십시오.",
                "지금은 섬길 주군을 정하지 못했습니다." } },
            { "diplomacy", new[] {
                "외교는 칼 없는 전쟁이지. 서신을 준비하라.",
                "동맹이든 협박이든, 명분이 중요하다.",
                "천하의 판세를 읽어야 한다. 사신을 보내라." } },
            { "event", new[] {
                "중대한 소식이 전해졌습니다. 어찌하시겠습니까?",
                "천하의 흐름이 요동치고 있습니다.",
                "이 일은 가볍게 넘길 수 없습니다." } },
            { "marriage", new[] {
                "인연이란 참으로 묘한 것이군요…",
                "이제 한 가문을 이루게 되었으니, 잘 부탁드립니다.",
                "혼례의 북소리가 울립니다." } },
            { "collateral", new[] {
                "제발… 가족을 걸고 도박이라니, 너무합니다…",
                "이 빚은 제가 갚겠습니다. 가족만은 놓아주세요…",
                "운명에 맡길 수밖에 없군요…" } },
            { "promotion", new[] {
                "이 중책을 맡겨 주시다니, 반드시 보답하겠습니다!",
                "더 큰 책임을 지게 되었군. 실망시키지 않겠다!",
                "영광입니다. 맡은 바 소임을 다하겠습니다!" } },
            { "result_good", new[] {
                "좋은 성과다! 이 기세를 이어가자!",
                "훌륭하군. 수고한 자들에게 상을 내려라!",
                "하늘이 우리 편인 모양이다!" } },
            { "result_bad", new[] {
                "큭, 아쉽군… 다음에는 만회하겠다.",
                "실패도 경험이다. 원인을 살펴라.",
                "오늘 운이 따르지 않는군." } },
        };

        // 능력치별 말투 접미/변형 (가장 높은 능력치 기준)
        private static string Flavor(Officer o, string text)
        {
            if (o == null || o.stats == null) return text;
            OfficerStats s = o.stats;
            int best = OfficerPortraits.BestStat(o);
            if (best < 85) return text;
            if (s.might == best)
                return text + " 내 무예 앞에서는 누구도 막지 못한다!";
            if (s.intelligence == best)
                return text + " 이미 계산은 끝났다.";
            if (s.leadership == best)
                return text + " 전군이 나를 따르라!";
            if (s.politics == best)
                return text + " 백성과 나라를 위한 길이다.";
            if (s.charm == best)
                return text + " 함께라면 못 할 일이 없지요.";
            return text;
        }

        public static DialogueLine Pick(string context, Officer speaker)
        {
            string[] pool;
            if (!Pools.TryGetValue(context, out pool) || pool.Length == 0)
                return new DialogueLine(speaker, "…");
            int idx;
            _rotation.TryGetValue(context, out idx);
            _rotation[context] = idx + 1;
            // 화자별로도 어긋나게 시작점을 흩음
            int offset = speaker != null && speaker.id != null
                ? Math.Abs(speaker.id.GetHashCode()) % pool.Length : 0;
            string text = pool[(idx + offset) % pool.Length];
            return new DialogueLine(speaker, Flavor(speaker, text));
        }

        /// <summary>도시 담당 장수: 플레이어 장수 우선, 없으면 도시 내
        /// 아군 중 관련 능력치 최고, 그래도 없으면 아무 장수.</summary>
        public static Officer Executor(GameState state, City city,
            string stat)
        {
            if (state == null) return null;
            if (state.PlayerOfficer != null &&
                (city == null ||
                 state.OfficerCity.ContainsKey(state.PlayerOfficerId) &&
                 state.OfficerCity[state.PlayerOfficerId] == city.id))
                return state.PlayerOfficer;
            if (city == null) return state.PlayerOfficer;
            Officer best = null;
            int bestVal = -1;
            foreach (Officer o in state.OfficersIn(city.id))
            {
                if (o == null || o.stats == null) continue;
                int v = stat == "might" ? o.stats.might
                    : stat == "intelligence" ? o.stats.intelligence
                    : stat == "politics" ? o.stats.politics
                    : stat == "charm" ? o.stats.charm
                    : o.stats.leadership;
                if (v > bestVal) { bestVal = v; best = o; }
            }
            return best ?? state.PlayerOfficer;
        }
    }

    /// <summary>
    /// 화면 하단 두루마리 대사창. 왼쪽 초상화 + 이름 + 타이프라이터 대사.
    /// 클릭/탭/스페이스/엔터: 현재 줄 완성 → 다음 줄 → 닫기.
    /// 꾹 누르기(마우스/터치/키): 타이프라이터 8배속 + 자동 진행.
    /// Esc/건너뛰기 버튼: 전체 건너뛰기. 큐로 이어서 표시되며
    /// 게임 흐름을 막지 않습니다(콜백은 닫힌 뒤 호출).
    /// </summary>
    public class DialogueScroll : MonoBehaviour
    {
        private class Entry
        {
            public List<DialogueLine> Lines;
            public Action OnComplete;
        }

        private static DialogueScroll _instance;
        private static readonly Queue<Entry> _queue = new Queue<Entry>();

        private RectTransform _root;
        private RectTransform _portraitHolder;
        private Text _nameText;
        private Text _bodyText;
        private Text _nextMark;
        private List<DialogueLine> _lines;
        private Action _onComplete;
        private int _index;
        private float _shown;      // 표시된 글자 수(소수)
        private float _holdTimer;  // 꾹 누른 뒤 자동 진행 타이머
        private float _openTime;

        public static bool IsOpen { get { return _instance != null; } }

        /// <summary>대사 표시. 설정에서 끄면 즉시 콜백만 호출.</summary>
        public static void Show(RectTransform parent,
            List<DialogueLine> lines, Action onComplete = null)
        {
            if (lines == null || lines.Count == 0)
            {
                if (onComplete != null) onComplete();
                return;
            }
            GameSettings.Load();
            if (!GameSettings.DialogueEnabled || parent == null)
            {
                if (onComplete != null) onComplete();
                return;
            }
            _queue.Enqueue(new Entry { Lines = lines, OnComplete = onComplete });
            if (_instance == null) Create(parent);
            else _instance.transform.SetAsLastSibling();
        }

        /// <summary>상황 대사 한 줄 간편 표시.</summary>
        public static void ShowContext(RectTransform parent, string context,
            Officer speaker, Action onComplete = null)
        {
            if (speaker == null)
            {
                if (onComplete != null) onComplete();
                return;
            }
            Show(parent,
                new List<DialogueLine> { DialogueLines.Pick(context, speaker) },
                onComplete);
        }

        private static void Create(RectTransform parent)
        {
            GameObject go = new GameObject("DialogueScroll",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            DialogueScroll view = go.AddComponent<DialogueScroll>();
            _instance = view;
            view.Build();
            view.NextEntry();
        }

        private void Build()
        {
            _root = GetComponent<RectTransform>();
            UiFactory.Stretch(_root);

            // 입력 캐처 (대사 중 뒤 화면 클릭 방지)
            Image catcher = gameObject.AddComponent<Image>();
            catcher.color = new Color(0f, 0f, 0f, 0.12f);

            // 두루마리 본체: 하단 양피지 배너
            RectTransform scroll = UiFactory.CreatePanel(_root, "Scroll",
                new Color(0.93f, 0.86f, 0.70f, 0.98f));
            scroll.anchorMin = new Vector2(0.5f, 0f);
            scroll.anchorMax = new Vector2(0.5f, 0f);
            scroll.pivot = new Vector2(0.5f, 0f);
            scroll.anchoredPosition = new Vector2(0f, 26f);
            scroll.sizeDelta = new Vector2(1120f, 176f);
            // 위/아래 금테
            foreach (float y in new[] { 0f, 168f })
            {
                RectTransform bar = UiFactory.CreatePanel(scroll, "GoldBar",
                    UiFactory.Accent);
                bar.anchorMin = bar.anchorMax = new Vector2(0.5f, 0f);
                bar.pivot = new Vector2(0.5f, 0f);
                bar.anchoredPosition = new Vector2(0f, y);
                bar.sizeDelta = new Vector2(1120f, 8f);
                bar.GetComponent<Image>().raycastTarget = false;
            }
            // 양쪽 두루마리 축
            foreach (float x in new[] { -566f, 566f })
            {
                RectTransform roller = UiFactory.CreatePanel(scroll, "Roller",
                    new Color(0.42f, 0.26f, 0.14f, 1f));
                roller.anchorMin = roller.anchorMax = new Vector2(0.5f, 0f);
                roller.pivot = new Vector2(0.5f, 0f);
                roller.anchoredPosition = new Vector2(x, -10f);
                roller.sizeDelta = new Vector2(26f, 196f);
                roller.GetComponent<Image>().raycastTarget = false;
                foreach (float y in new[] { -14f, 182f })
                {
                    RectTransform knob = UiFactory.CreatePanel(scroll, "Knob",
                        UiFactory.Accent);
                    knob.anchorMin = knob.anchorMax = new Vector2(0.5f, 0f);
                    knob.pivot = new Vector2(0.5f, 0.5f);
                    knob.anchoredPosition = new Vector2(x, y + 8f);
                    knob.sizeDelta = new Vector2(36f, 36f);
                    Image knobImg = knob.GetComponent<Image>();
                    knobImg.sprite = UiFactory.CircleSprite();
                    knobImg.raycastTarget = false;
                }
            }

            // 초상화 자리 (왼쪽, 금테)
            _portraitHolder = UiFactory.CreatePanel(scroll, "PortraitHolder",
                UiFactory.Accent);
            _portraitHolder.anchorMin = _portraitHolder.anchorMax =
                new Vector2(0f, 0.5f);
            _portraitHolder.pivot = new Vector2(0f, 0.5f);
            _portraitHolder.anchoredPosition = new Vector2(22f, 0f);
            _portraitHolder.sizeDelta = new Vector2(144f, 144f);
            _portraitHolder.GetComponent<Image>().raycastTarget = false;

            // 이름표
            _nameText = UiFactory.CreateText(scroll, "Name", "", 24,
                new Color(0.35f, 0.18f, 0.05f), TextAnchor.MiddleLeft);
            _nameText.fontStyle = FontStyle.Bold;
            _nameText.raycastTarget = false;
            _nameText.rectTransform.anchorMin =
                _nameText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _nameText.rectTransform.pivot = new Vector2(0f, 1f);
            _nameText.rectTransform.anchoredPosition =
                new Vector2(188f, -18f);
            _nameText.rectTransform.sizeDelta = new Vector2(760f, 34f);

            // 대사 본문
            _bodyText = UiFactory.CreateText(scroll, "Body", "", 25,
                new Color(0.16f, 0.12f, 0.08f), TextAnchor.UpperLeft);
            _bodyText.raycastTarget = false;
            _bodyText.lineSpacing = 1.15f;
            _bodyText.rectTransform.anchorMin =
                _bodyText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _bodyText.rectTransform.pivot = new Vector2(0f, 1f);
            _bodyText.rectTransform.anchoredPosition =
                new Vector2(188f, -58f);
            _bodyText.rectTransform.sizeDelta = new Vector2(880f, 84f);

            // 다음 표시 ▼ (깜빡임)
            _nextMark = UiFactory.CreateText(scroll, "NextMark", "▼", 22,
                new Color(0.55f, 0.35f, 0.10f), TextAnchor.MiddleCenter);
            _nextMark.raycastTarget = false;
            _nextMark.rectTransform.anchorMin =
                _nextMark.rectTransform.anchorMax = new Vector2(1f, 0f);
            _nextMark.rectTransform.pivot = new Vector2(1f, 0f);
            _nextMark.rectTransform.anchoredPosition =
                new Vector2(-24f, 30f);
            _nextMark.rectTransform.sizeDelta = new Vector2(36f, 30f);

            // 조작 힌트
            Text hint = UiFactory.CreateText(scroll, "Hint",
                "클릭/스페이스 다음 · 꾹 누르면 빨리감기 · Esc 건너뛰기",
                15, new Color(0.45f, 0.36f, 0.24f),
                TextAnchor.MiddleRight);
            hint.raycastTarget = false;
            hint.rectTransform.anchorMin = hint.rectTransform.anchorMax =
                new Vector2(1f, 0f);
            hint.rectTransform.pivot = new Vector2(1f, 0f);
            hint.rectTransform.anchoredPosition = new Vector2(-64f, 8f);
            hint.rectTransform.sizeDelta = new Vector2(560f, 24f);

            // 건너뛰기 버튼
            Button skip = UiFactory.CreateButton(scroll, "Skip", "건너뛰기 ≫",
                16, new Color(0.55f, 0.38f, 0.16f), SkipAll);
            RectTransform skipRt = skip.GetComponent<RectTransform>();
            skipRt.anchorMin = skipRt.anchorMax = new Vector2(1f, 1f);
            skipRt.pivot = new Vector2(1f, 1f);
            skipRt.anchoredPosition = new Vector2(-18f, -14f);
            skipRt.sizeDelta = new Vector2(128f, 38f);

            // 등장: 아래에서 두루마리처럼 올라옴
            scroll.anchoredPosition = new Vector2(0f, -190f);
            StartCoroutine(SlideIn(scroll));
            _openTime = Time.unscaledTime;
        }

        private System.Collections.IEnumerator SlideIn(RectTransform scroll)
        {
            float t = 0f;
            while (t < 1f && scroll != null)
            {
                t += Time.unscaledDeltaTime / 0.28f;
                float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
                scroll.anchoredPosition =
                    new Vector2(0f, Mathf.Lerp(-190f, 26f, e));
                yield return null;
            }
            if (scroll != null)
                scroll.anchoredPosition = new Vector2(0f, 26f);
        }

        private void NextEntry()
        {
            if (_queue.Count == 0)
            {
                _instance = null;
                Destroy(gameObject);
                return;
            }
            Entry entry = _queue.Dequeue();
            _lines = entry.Lines;
            _onComplete = entry.OnComplete;
            _index = 0;
            ShowLine();
        }

        private void ShowLine()
        {
            DialogueLine line = _lines[_index];
            _shown = 0f;
            _holdTimer = 0f;
            _nameText.text = line.SpeakerName;
            _bodyText.text = "";
            // 초상화 교체
            for (int i = _portraitHolder.childCount - 1; i >= 0; i--)
                Destroy(_portraitHolder.GetChild(i).gameObject);
            RectTransform holder = UiFactory.CreatePanel(_portraitHolder,
                "Face", Color.clear);
            UiFactory.Stretch(holder);
            holder.offsetMin = new Vector2(4f, 4f);
            holder.offsetMax = new Vector2(-4f, -4f);
            holder.GetComponent<Image>().raycastTarget = false;
            if (!string.IsNullOrEmpty(line.VirtualPortraitId))
            {
                Sprite sprite = ArtLoader.LoadSprite(
                    "Commercial/VirtualPortraits/" +
                    line.VirtualPortraitId);
                if (sprite != null)
                {
                    RectTransform face = UiFactory.CreatePanel(holder,
                        "VirtualFace", Color.white);
                    UiFactory.Stretch(face);
                    Image faceImg = face.GetComponent<Image>();
                    faceImg.sprite = sprite;
                    faceImg.preserveAspect = true;
                    faceImg.raycastTarget = false;
                }
                else
                {
                    OfficerPortraitView fallback =
                        OfficerPortraits.Create(holder, null, 136f);
                    PlaceCenter(fallback.GetComponent<RectTransform>());
                }
            }
            else if (line.Woman != null)
            {
                CommonWomanPortraitView woman =
                    CommonWomanPortraitView.Create(holder, 136f, line.Woman);
                PlaceCenter(woman.GetComponent<RectTransform>());
            }
            else
            {
                OfficerPortraitView portrait =
                    OfficerPortraits.Create(holder, line.Speaker, 136f);
                PlaceCenter(portrait.GetComponent<RectTransform>());
            }
        }

        private static void PlaceCenter(RectTransform rt)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
        }

        private string CurrentText
        {
            get { return _lines != null && _index < _lines.Count
                ? _lines[_index].Text : ""; }
        }

        private bool LineComplete
        {
            get { return _shown >= CurrentText.Length; }
        }

        private void Advance()
        {
            if (!LineComplete)
            {
                _shown = CurrentText.Length;
                _bodyText.text = CurrentText;
                return;
            }
            _index++;
            if (_index >= _lines.Count)
            {
                Action cb = _onComplete;
                _onComplete = null;
                _lines = null;
                NextEntry();
                if (cb != null) cb();
            }
            else ShowLine();
        }

        private void SkipAll()
        {
            // 현재 항목 + 큐 전체 건너뛰기 (콜백은 모두 호출)
            var callbacks = new List<Action>();
            if (_onComplete != null) callbacks.Add(_onComplete);
            while (_queue.Count > 0)
            {
                Entry e = _queue.Dequeue();
                if (e.OnComplete != null) callbacks.Add(e.OnComplete);
            }
            _onComplete = null;
            _lines = null;
            _instance = null;
            Destroy(gameObject);
            foreach (Action cb in callbacks) cb();
        }

        private void Update()
        {
            if (_lines == null) return;
            float dt = Time.unscaledDeltaTime;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                SkipAll();
                return;
            }

            bool held = Input.GetMouseButton(0) ||
                        Input.touchCount > 0 ||
                        Input.GetKey(KeyCode.Space) ||
                        Input.GetKey(KeyCode.Return) ||
                        Input.GetKey(KeyCode.KeypadEnter);
            bool pressed = Input.GetMouseButtonDown(0) ||
                           Input.GetKeyDown(KeyCode.Space) ||
                           Input.GetKeyDown(KeyCode.Return) ||
                           Input.GetKeyDown(KeyCode.KeypadEnter) ||
                           (Input.touchCount > 0 &&
                            Input.GetTouch(0).phase == TouchPhase.Began);
            // 열린 직후 같은 클릭으로 바로 넘어가지 않게
            if (Time.unscaledTime - _openTime < 0.15f) pressed = false;

            // 타이프라이터 (꾹 누르면 8배속)
            if (!LineComplete)
            {
                _shown += dt * (held ? 360f : 45f);
                int n = Mathf.Min(CurrentText.Length,
                    Mathf.FloorToInt(_shown));
                _bodyText.text = CurrentText.Substring(0, n);
            }
            _nextMark.gameObject.SetActive(LineComplete);
            if (LineComplete)
            {
                float blink = 0.45f + 0.55f *
                    Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f));
                Color c = _nextMark.color;
                c.a = blink;
                _nextMark.color = c;
            }

            if (pressed)
            {
                // 건너뛰기 버튼 위 클릭은 버튼이 처리
                if (!PointerOverSkip()) Advance();
                _holdTimer = 0f;
                return;
            }
            // 꾹 누르고 있으면 완성된 줄을 빠르게 넘김
            if (held && LineComplete)
            {
                _holdTimer += dt;
                if (_holdTimer > 0.28f)
                {
                    _holdTimer = 0f;
                    Advance();
                }
            }
            else _holdTimer = 0f;
        }

        private bool PointerOverSkip()
        {
            if (UnityEngine.EventSystems.EventSystem.current == null)
                return false;
            var go = UnityEngine.EventSystems.EventSystem.current
                .currentSelectedGameObject;
            return go != null && go.name == "Skip";
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}
