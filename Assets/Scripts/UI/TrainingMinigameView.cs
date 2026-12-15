using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 훈련 명령 미니게임 (부대 지휘 타이밍).
    /// 흩어진 부대 8개와 충원 부대 2개를 진형 신호에 맞춰 같은
    /// 표식의 자리로 이동시킵니다. 충원 부대는 진형의 빈틈 자리에
    /// 배치합니다. 빨리 정확히 갖출수록 성과가 좋고 퍼펙트급에서
    /// 통솔 경험치가 크게 쌓입니다. 자동훈련 구독/자동 명령은
    /// 담당 통솔 비례 상한만 유지하며 경험치가 거의 오르지 않습니다.
    /// 패스 버튼은 항상 보입니다: 시작 전이면 자동 명령으로,
    /// 도중이면 자동 성과 수준 하한으로 즉시 넘깁니다.
    /// </summary>
    public class TrainingMinigameView : MonoBehaviour
    {
        private const int UnitCount = 10;
        private static readonly string[] Marks =
            { "A", "B", "C", "D", "E", "F", "G", "H", "+", "+" };

        private GameState _state;
        private City _city;
        private CityState _cs;
        private Officer _executor;
        private Action<string> _onComplete;
        private readonly System.Random _rng = new System.Random();

        private readonly bool[] _placed = new bool[UnitCount];
        private readonly bool[] _slotFilled = new bool[UnitCount];
        private readonly Button[] _unitButtons = new Button[UnitCount];
        private readonly Button[] _slotButtons = new Button[UnitCount];
        private readonly RectTransform[] _flagRects =
            new RectTransform[UnitCount];
        private readonly RectTransform[] _slotFlagRects =
            new RectTransform[UnitCount];
        private readonly Vector2[] _unitPos = new Vector2[UnitCount];
        private readonly Vector2[] _slotPos = new Vector2[UnitCount];
        private int _selected = -1;
        private int _placedCount;
        private int _mistakes;
        private float _timeLimit = 40f;
        private float _timeLeft = 40f;
        private bool _started;
        private bool _applied;
        private string _resultMsg;

        private Text _statusText;
        private Text _timeText;
        private RectTransform _introPanel;
        private Button _passButton;
        private Button _closeButton;

        public static TrainingMinigameView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("TrainingMinigame",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TrainingMinigameView view =
                go.AddComponent<TrainingMinigameView>();
            Officer dialogueSpeaker =
                DialogueLines.Executor(state, city, "leadership");
            Action<string> wrappedComplete = msg =>
            {
                bool good = msg != null &&
                    (msg.Contains("성공") || msg.Contains("대박") ||
                     msg.Contains("승리") || msg.Contains("풍년") ||
                     msg.Contains("잭팟") || msg.Contains("당첨"));
                DialogueScroll.ShowContext(parent,
                    good ? "result_good" : "result_bad",
                    dialogueSpeaker,
                    () => { if (onComplete != null) onComplete(msg); });
            };
            view.Build(state, city, wrappedComplete);
            DialogueScroll.ShowContext(parent, "training",
                dialogueSpeaker);
            return view;
        }

        private void Build(GameState state, City city,
            Action<string> onComplete)
        {
            _state = state;
            _city = city;
            _onComplete = onComplete;
            if (_state != null && _city != null)
            {
                _state.Cities.TryGetValue(_city.id, out _cs);
                _executor = _state.BestOfficerForCommand(_city.id,
                    _state.PlayerFactionId, GameState.CityCommand.Train);
            }
            int leadership = _executor != null
                ? _state.EffectiveStat(_executor, "leadership") : 50;
            // 통솔이 높을수록 신호가 명확해 제한 시간이 넉넉합니다.
            _timeLimit = 30f + leadership / 5f;
            _timeLeft = _timeLimit;

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.9f, CommandKind.Train);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.07f, 0.09f, 0.12f, 0.98f);

            Text title = UiFactory.CreateText(root, "Title",
                L.F("training_title",
                    _city != null ? L.Name(_city) : "",
                    _cs != null ? (int)Math.Round(_cs.Training) : 50,
                    _executor != null ? L.Name(_executor) : "-",
                    leadership),
                27, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 322, 1120, 38);

            _statusText = UiFactory.CreateText(root, "Status",
                L.Get("training_hint"), 19, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            Place(_statusText.rectTransform, 0, 282, 1120, 30);
            _timeText = UiFactory.CreateText(root, "Time", "", 17,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(_timeText.rectTransform, 0, 248, 900, 26);

            // 왼쪽: 흩어진 부대 (충원 부대 2개는 후방)
            var order = new List<int>();
            for (int i = 0; i < UnitCount; i++) order.Add(i);
            Shuffle(order);
            for (int k = 0; k < UnitCount; k++)
            {
                int unit = order[k];
                int col = k % 2;
                int row = k / 2;
                float x = -505f + col * 150f;
                float y = 165f - row * 82f;
                bool reinforcement = unit >= 8;
                Button b = UiFactory.CreateButton(root, "Unit_" + unit,
                    L.F(reinforcement
                        ? "training_unit_reinforce" : "training_unit",
                        Marks[unit]),
                    18, reinforcement
                        ? new Color(0.25f, 0.42f, 0.55f)
                        : new Color(0.38f, 0.34f, 0.24f),
                    () => SelectUnit(unit));
                Place(b.GetComponent<RectTransform>(), x, y, 138, 68);
                _unitButtons[unit] = b;
                _unitPos[unit] = new Vector2(x, y);
                // 부대 깃발 그림
                RectTransform flagRt = UiFactory.CreatePanel(
                    b.GetComponent<RectTransform>(), "Flag",
                    reinforcement
                        ? new Color(0.55f, 0.85f, 1f)
                        : new Color(0.95f, 0.55f, 0.4f));
                Image flag = flagRt.GetComponent<Image>();
                flag.sprite = MinigameFx.FlagSprite();
                flag.raycastTarget = false;
                Place(flagRt, -44, 8, 44, 44);
                _flagRects[unit] = flagRt;
                // 깃발 펄럭임 (순차 딜레이)
                RectTransform capturedFlag = flagRt;
                RealFx.Tween(capturedFlag, 0.01f, k * 0.07f,
                    t => true,
                    () => RealFx.Wave(capturedFlag, 1.5f, 1f));
            }

            // 오른쪽: 진형 자리 (5x2, 마지막 두 자리가 충원 빈틈)
            for (int i = 0; i < UnitCount; i++)
            {
                int col = i % 5;
                int row = i / 5;
                float x = -105f + col * 150f;
                float y = 110f - row * 150f;
                int slot = i;
                Button b = UiFactory.CreateButton(root, "Slot_" + i,
                    L.F(i >= 8
                        ? "training_slot_gap" : "training_slot",
                        Marks[i]),
                    19, new Color(0.16f, 0.20f, 0.17f),
                    () => PlaceUnit(slot));
                Place(b.GetComponent<RectTransform>(), x, y, 138, 118);
                _slotButtons[i] = b;
                _slotPos[i] = new Vector2(x, y);
            }

            _passButton = UiFactory.CreateButton(root, "Pass",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight,
                OnPass);
            Place(_passButton.GetComponent<RectTransform>(),
                -230, -292, 420, 48);
            _closeButton = UiFactory.CreateButton(root, "Close",
                L.Get("confirm"), 18, UiFactory.Accent, Close);
            Place(_closeButton.GetComponent<RectTransform>(),
                230, -292, 300, 48);
            _closeButton.gameObject.SetActive(false);

            UiFactory.CreateBackButton(root, OnBack);
            BuildIntro(root, leadership);
            RefreshTime();
        }

        private void BuildIntro(RectTransform root, int leadership)
        {
            _introPanel = UiFactory.CreatePanel(root, "Intro",
                new Color(0.11f, 0.13f, 0.16f, 0.97f));
            Place(_introPanel, 0, 0, 800, 400);
            Text body = UiFactory.CreateText(_introPanel, "IntroBody",
                L.F("training_intro",
                    GameState.CommandCost(GameState.CityCommand.Train),
                    leadership, Mathf.RoundToInt(_timeLimit)),
                19, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(body.rectTransform, 0, 72, 720, 210);
            Button start = UiFactory.CreateButton(_introPanel, "Start",
                L.Get("training_start"), 20, UiFactory.Accent, () =>
                {
                    _introPanel.gameObject.SetActive(false);
                    _started = true;
                    _statusText.text = L.Get("training_signal");
                    SoundManager.Ensure().PlaySfx("drum");
                    for (int i = 0; i < UnitCount; i++)
                        if (_flagRects[i] != null)
                        {
                            _flagRects[i].localScale = Vector3.one;
                            RealFx.Wave(_flagRects[i], 1.4f, 1.1f);
                        }
                });
            Place(start.GetComponent<RectTransform>(), -255, -120,
                240, 54);
            Button pass = UiFactory.CreateButton(_introPanel, "PassIntro",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight,
                OnPass);
            Place(pass.GetComponent<RectTransform>(), 0, -120, 240, 54);
            Button back = UiFactory.CreateButton(_introPanel, "Back",
                L.Get("back"), 18, UiFactory.PanelLight, Close);
            Place(back.GetComponent<RectTransform>(), 255, -120,
                240, 54);
        }

        private void Update()
        {
            if (!_started || _applied) return;
            _timeLeft -= Time.deltaTime;
            if (_timeLeft <= 0f)
            {
                _timeLeft = 0f;
                Finish(Score());
            }
            RefreshTime();
        }

        private void SelectUnit(int unit)
        {
            if (!_started || _applied || _placed[unit]) return;
            _selected = unit;
            for (int i = 0; i < UnitCount; i++)
            {
                if (_unitButtons[i] == null || _placed[i]) continue;
                Image img = _unitButtons[i].GetComponent<Image>();
                if (img != null)
                    img.color = i == unit
                        ? UiFactory.Accent
                        : i >= 8
                            ? new Color(0.25f, 0.42f, 0.55f)
                            : new Color(0.38f, 0.34f, 0.24f);
            }
            _statusText.text = L.F("training_selected", Marks[unit]);
            // 선택 부대 행진 보브 + 깃발 펄럭임
            RectTransform unitRt =
                _unitButtons[unit].GetComponent<RectTransform>();
            unitRt.localRotation = Quaternion.identity;
            unitRt.anchoredPosition = _unitPos[unit];
            RealFx.Bob(unitRt, 0.55f, 8f, 3.4f);
            if (_flagRects[unit] != null)
            {
                _flagRects[unit].localScale = Vector3.one;
                RealFx.Wave(_flagRects[unit], 1.1f, 1.2f);
            }
        }

        private void PlaceUnit(int slot)
        {
            if (!_started || _applied || _selected < 0 ||
                _slotFilled[slot]) return;
            int unit = _selected;
            bool correct = unit == slot ||
                (unit >= 8 && slot >= 8); // 충원은 어느 빈틈이든 가능
            if (!correct)
            {
                MinigameFx.Flash(GetComponent<RectTransform>(),
                    new Color(0.75f, 0.2f, 0.2f), 0.18f);
                RectTransform wrongUnitRt = _unitButtons[unit]
                    .GetComponent<RectTransform>();
                RectTransform wrongSlotRt = _slotButtons[slot]
                    .GetComponent<RectTransform>();
                wrongUnitRt.anchoredPosition = _unitPos[unit];
                wrongSlotRt.anchoredPosition = _slotPos[slot];
                RealFx.Shake(wrongUnitRt, 9f, 0.32f);
                RealFx.Shake(wrongSlotRt, 7f, 0.32f);
                SoundManager.Ensure().PlaySfx("error");
                _mistakes++;
                _timeLeft = Math.Max(0f, _timeLeft - 2f);
                _statusText.text = L.F("training_wrong", Marks[unit],
                    Marks[slot], _mistakes);
                RefreshTime();
                return;
            }
            _placed[unit] = true;
            _slotFilled[slot] = true;
            _placedCount++;
            _selected = -1;
            _unitButtons[unit].gameObject.SetActive(false);
            Image slotImg = _slotButtons[slot].GetComponent<Image>();
            if (slotImg != null)
                slotImg.color = new Color(0.30f, 0.52f, 0.30f);
            Text label = _slotButtons[slot]
                .GetComponentInChildren<Text>();
            if (label != null)
                label.text = L.F("training_slot_done", Marks[slot]);
            // 배치 성공: 깃발이 꽂히는 폭발 + 링
            Vector2 slotPos = _slotButtons[slot]
                .GetComponent<RectTransform>().anchoredPosition;
            MinigameFx.Burst(GetComponent<RectTransform>(), slotPos,
                new Color(0.55f, 1f, 0.6f), 20, 280f);
            MinigameFx.RingPulse(GetComponent<RectTransform>(),
                slotPos, new Color(1f, 0.9f, 0.45f), 170f);
            MinigameFx.FloatingText(GetComponent<RectTransform>(),
                slotPos + new Vector2(0f, 74f), "◎",
                new Color(0.6f, 1f, 0.65f), 36);
            // 북소리 + 베기 아크 + 자리에 깃발 꽂기
            SoundManager.Ensure().PlaySfx("drum");
            RealFx.SlashArc(GetComponent<RectTransform>(), slotPos,
                -35f, new Color(1f, 0.88f, 0.45f, 0.95f), 200f);
            RectTransform slotFlag = UiFactory.CreatePanel(
                _slotButtons[slot].GetComponent<RectTransform>(),
                "SlotFlag", unit >= 8
                    ? new Color(0.55f, 0.85f, 1f)
                    : new Color(0.95f, 0.55f, 0.4f));
            Image slotFlagImg = slotFlag.GetComponent<Image>();
            if (slotFlagImg != null)
            {
                slotFlagImg.sprite = MinigameFx.FlagSprite();
                slotFlagImg.raycastTarget = false;
            }
            Place(slotFlag, -44, 26, 48, 48);
            _slotFlagRects[slot] = slotFlag;
            RealFx.PopIn(slotFlag, 0f, 0.36f);
            RealFx.Tween(slotFlag, 0.01f, 0.38f, t => true, () =>
            {
                slotFlag.localScale = Vector3.one;
                RealFx.Wave(slotFlag, 1.5f, 1.2f);
            });
            // 북 박동 리플: 채워진 자리들이 순차로 펄스
            for (int i = 0; i < UnitCount; i++)
            {
                if (!_slotFilled[i] || _slotButtons[i] == null)
                    continue;
                RectTransform filledRt = _slotButtons[i]
                    .GetComponent<RectTransform>();
                float peak = i == slot ? 1.15f : 1.06f;
                if (i == slot)
                {
                    filledRt.localScale = Vector3.one;
                    RealFx.ZoomPulse(filledRt, peak, 0.34f);
                }
                else
                {
                    RealFx.Tween(filledRt, 0.01f,
                        0.05f + Mathf.Abs(i - slot) * 0.045f,
                        t => true, () =>
                        {
                            filledRt.localScale = Vector3.one;
                            RealFx.ZoomPulse(filledRt, peak, 0.30f);
                        });
                }
            }
            _statusText.text = L.F("training_progress",
                _placedCount, UnitCount, _mistakes);
            if (_placedCount >= UnitCount) Finish(Score());
        }

        private float Score()
        {
            float completion = (float)_placedCount / UnitCount;
            float speed = _timeLimit > 0f
                ? Mathf.Clamp01(_timeLeft / _timeLimit) : 0f;
            float accuracy = Mathf.Clamp01(
                1f - _mistakes * 0.12f);
            float score = completion * 0.65f +
                (completion >= 1f ? speed * 0.25f : speed * 0.08f) +
                accuracy * 0.10f;
            return Mathf.Clamp01(score);
        }

        /// <summary>뒤로: 시작 전이면 취소, 진행 중이면 패스와 같은 정산.</summary>
        private void OnBack()
        {
            if (_applied) { Close(); return; }
            if (_placedCount == 0 && _mistakes == 0) { Close(); return; }
            OnPass();
        }

        private bool _autoShown;
        private void OnPass()
        {
            if (_autoShown || _applied) { OnPassAuto(); return; }
            _autoShown = true;
            AutoProgressView.Show(
                GetComponent<RectTransform>(),
                L.Get("cmd_train_auto"), _executor,
                _executor != null ? _state.EffectiveStat(
                    _executor, "leadership") : 50,
                L.Get("auto_cap_pass"), "🚩", OnPassAuto);
        }

        private void OnPassAuto()
        {
            if (_applied) return;
            if (_placedCount == 0 && _mistakes == 0)
            {
                // 시작 전 패스: 미니게임 없이 자동 훈련 명령으로 처리
                _applied = true;
                _resultMsg = _state != null && _city != null
                    ? _state.PassMinigame(_state.PlayerFactionId,
                        _city.id, GameState.CityCommand.Train, _rng)
                    : null;
                ShowResult(_resultMsg);
                return;
            }
            // 도중 패스: 자동 성과 수준 하한으로 즉시 판정
            Finish(GameState.PassScore(Score(), _executor != null
                ? _state.EffectiveStat(_executor, "leadership") : 50));
        }

        private void Finish(float score)
        {
            if (_applied) return;
            _applied = true;
            _resultMsg = _state != null && _city != null
                ? _state.ApplyTrainingResult(_state.PlayerFactionId,
                    _city.id, score, _rng)
                : null;
            ShowResult((_resultMsg ?? L.Get("training_cannot")) +
                " · " + L.F("grade_label",
                    L.Get(GameState.GradeKey(
                        GameState.GradeOf(score)))));
        }

        private void ShowResult(string text)
        {
            if (_introPanel != null)
                _introPanel.gameObject.SetActive(false);
            for (int i = 0; i < UnitCount; i++)
                if (_slotFlagRects[i] != null)
                {
                    _slotFlagRects[i].localScale = Vector3.one;
                    RealFx.Wave(_slotFlagRects[i], 1.6f, 1.2f);
                }
            _statusText.text = text;
            _passButton.gameObject.SetActive(false);
            _closeButton.gameObject.SetActive(true);
        }

        private void Close()
        {
            string msg = _resultMsg;
            UiTransitions.PopOutAndDestroy(gameObject);
            if (_onComplete != null) _onComplete(msg);
        }

        private void RefreshTime()
        {
            if (_timeText == null) return;
            _timeText.text = L.F("training_time",
                Mathf.CeilToInt(_timeLeft), _placedCount, UnitCount,
                _mistakes);
        }

        private void Shuffle(List<int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                int tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        private static void Place(RectTransform rt, float x, float y,
            float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
