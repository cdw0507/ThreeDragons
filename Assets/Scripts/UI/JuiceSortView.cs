using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 도시개발 미니게임 (색깔 주스 옮겨담기 / water sort).
    /// 병을 눌러 고르고 다른 병을 누르면 위쪽 같은 색 층이 한꺼번에
    /// 부어집니다. 같은 색 4층으로 가득 찬 병은 ✔ 봉인되고,
    /// 완료 병 수만큼 개발도가 오릅니다. 정치가 높을수록 색 종류가
    /// 늘지만 빈 병과 힌트·되돌리기가 많아 유리합니다.
    /// 패스는 자동 개발, 뒤로는 현재 완료분 정산입니다.
    /// </summary>
    public class JuiceSortView : MonoBehaviour
    {
        private const int Capacity = 4;

        private static readonly Color[] Palette =
        {
            new Color(0.92f, 0.25f, 0.28f), // 빨강 (딸기)
            new Color(0.98f, 0.58f, 0.16f), // 주황 (귤)
            new Color(0.98f, 0.85f, 0.22f), // 노랑 (레몬)
            new Color(0.35f, 0.80f, 0.35f), // 초록 (청포도)
            new Color(0.25f, 0.55f, 0.95f), // 파랑 (소다)
            new Color(0.62f, 0.38f, 0.92f), // 보라 (포도)
        };
        private static readonly string[] ColorKeys =
        {
            "juice_red", "juice_orange", "juice_yellow",
            "juice_green", "juice_blue", "juice_purple",
        };

        private GameState _state;
        private City _city;
        private CityState _cs;
        private Action<string> _onComplete;
        private readonly System.Random _rng = new System.Random();

        private int _politics = 50;
        private int _colorCount = 4;
        private int _emptyCount = 1;
        private int _hintsLeft;
        private int _undosLeft;
        private readonly List<List<int>> _bottles =
            new List<List<int>>();
        private readonly Stack<string> _history = new Stack<string>();
        private int _selected = -1;
        private int _moves;
        private bool _started;
        private bool _applied;
        private bool _animating;
        private string _resultMsg;

        private readonly List<RectTransform> _bottleRts =
            new List<RectTransform>();
        private readonly List<Image[]> _layerImages =
            new List<Image[]>();
        private readonly List<Text> _sealLabels = new List<Text>();
        private readonly List<Vector2> _bottlePos =
            new List<Vector2>();
        private Text _statusText;
        private Text _infoText;
        private RectTransform _introPanel;
        private Button _passButton;
        private Button _hintButton;
        private Button _undoButton;
        private Button _closeButton;

        public static JuiceSortView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("JuiceSort",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            JuiceSortView view = go.AddComponent<JuiceSortView>();
            Officer speaker =
                DialogueLines.Executor(state, city, "politics");
            Action<string> wrapped = msg =>
            {
                bool good = msg != null &&
                    (msg.Contains("완료") || msg.Contains("성공") ||
                     msg.Contains("대박") || msg.Contains("complete"));
                DialogueScroll.ShowContext(parent,
                    good ? "result_good" : "result_bad", speaker,
                    () => { if (onComplete != null) onComplete(msg); });
            };
            view.Build(state, city, wrapped);
            DialogueScroll.ShowContext(parent, "develop", speaker);
            return view;
        }

        private void Build(GameState state, City city,
            Action<string> onComplete)
        {
            _state = state;
            _city = city;
            _onComplete = onComplete;
            if (_state != null && _city != null)
                _state.Cities.TryGetValue(_city.id, out _cs);
            Officer executor = _state != null && _city != null
                ? _state.BestOfficerForCommand(_city.id,
                    _state.PlayerFactionId, GameState.CityCommand.Develop)
                : null;
            _politics = executor != null
                ? Mathf.RoundToInt(
                    _state.ManualStat(executor, "politics"))
                : 50;
            // 정치가 높으면 색이 늘지만 빈 병·힌트·되돌리기도 늘어납니다.
            _colorCount = _politics >= 80 ? 6
                : _politics >= 60 ? 5 : 4;
            _emptyCount = _politics >= 70 ? 2 : 1;
            _hintsLeft = 1 + _politics / 30;
            _undosLeft = 2 + _politics / 25;
            GeneratePuzzle();

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.9f, CommandKind.Management);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.10f, 0.09f, 0.16f, 0.98f);
            MinigameFx.SparkleField(root, new Color(1f, 0.85f, 0.4f), 26);

            Text title = UiFactory.CreateText(root, "Title",
                L.F("juice_title",
                    _city != null ? L.Name(_city) : "",
                    _cs != null ? _cs.Development : 0),
                28, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 322, 1000, 38);

            _statusText = UiFactory.CreateText(root, "Status",
                L.Get("juice_hint_pick"), 20, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            Place(_statusText.rectTransform, 0, 278, 1120, 32);

            _infoText = UiFactory.CreateText(root, "Info", "", 17,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(_infoText.rectTransform, 0, 244, 1120, 26);

            BuildBottles(root);

            _hintButton = UiFactory.CreateButton(root, "Hint",
                L.Get("juice_hint"), 17,
                new Color(0.30f, 0.42f, 0.62f), OnHint);
            Place(_hintButton.GetComponent<RectTransform>(),
                -330, -292, 300, 46);
            _undoButton = UiFactory.CreateButton(root, "Undo",
                L.Get("juice_undo"), 17, UiFactory.PanelLight,
                OnUndo);
            Place(_undoButton.GetComponent<RectTransform>(),
                0, -292, 300, 46);
            _passButton = UiFactory.CreateButton(root, "Pass",
                L.Get("minigame_pass_auto"), 17, UiFactory.PanelLight,
                OnPass);
            Place(_passButton.GetComponent<RectTransform>(),
                330, -292, 300, 46);
            _closeButton = UiFactory.CreateButton(root, "Close",
                L.Get("confirm"), 18, UiFactory.Accent, Close);
            Place(_closeButton.GetComponent<RectTransform>(),
                0, -292, 300, 46);
            _closeButton.gameObject.SetActive(false);

            UiFactory.CreateBackButton(root, OnBack);
            BuildIntro(root);
            RefreshAll();
        }

        private void BuildIntro(RectTransform root)
        {
            _introPanel = UiFactory.CreatePanel(root, "Intro",
                new Color(0.14f, 0.12f, 0.22f, 0.97f));
            Place(_introPanel, 0, 0, 820, 400);
            Text body = UiFactory.CreateText(_introPanel, "IntroBody",
                L.F("juice_intro",
                    GameState.CommandCost(
                        GameState.CityCommand.Develop),
                    _colorCount, _emptyCount, _politics,
                    _hintsLeft, _undosLeft),
                19, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(body.rectTransform, 0, 74, 740, 210);
            Button start = UiFactory.CreateButton(_introPanel, "Start",
                L.Get("juice_start"), 20, UiFactory.Accent, () =>
                {
                    _introPanel.gameObject.SetActive(false);
                    _started = true;
                    Sfx("drum");
                    for (int i = 0; i < _bottleRts.Count; i++)
                        RealFx.PopIn(_bottleRts[i], i * 0.06f, 0.4f);
                    RefreshAll();
                });
            Place(start.GetComponent<RectTransform>(),
                -255, -118, 240, 54);
            Button pass = UiFactory.CreateButton(_introPanel, "Pass",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight,
                OnPass);
            Place(pass.GetComponent<RectTransform>(), 0, -118, 240, 54);
            Button back = UiFactory.CreateButton(_introPanel, "Back",
                L.Get("back"), 18, UiFactory.PanelLight, Close);
            Place(back.GetComponent<RectTransform>(), 255, -118, 240, 54);
        }

        // ---------- 퍼즐 생성 (순환 패턴, 항상 풀 수 있음) ----------

        private void GeneratePuzzle()
        {
            // 순환 패턴: 병마다 색 구간이 다음 색으로 이어져 각 색이
            // 정확히 4층씩 있고, 빈 병이 있으면 항상 풀 수 있습니다.
            // 색 순서와 병 순서를 섞어 매번 다르게 보입니다.
            int[][] patterns =
            {
                new[] { 2, 1, 1 }, new[] { 1, 2, 1 },
                new[] { 1, 1, 2 }, new[] { 1, 1, 1, 1 },
                new[] { 2, 2 },
            };
            int[] pattern = patterns[_rng.Next(patterns.Length)];
            var colors = new List<int>();
            for (int c = 0; c < _colorCount; c++) colors.Add(c);
            Shuffle(colors);
            _bottles.Clear();
            for (int i = 0; i < _colorCount; i++)
            {
                var bottle = new List<int>();
                for (int j = 0; j < pattern.Length; j++)
                    for (int k = 0; k < pattern[j]; k++)
                        bottle.Add(colors[(i + j) % _colorCount]);
                _bottles.Add(bottle);
            }
            for (int e = 0; e < _emptyCount; e++)
                _bottles.Add(new List<int>());
            // 병 순서 섞기 (빈 병 위치도 무작위)
            for (int i = _bottles.Count - 1; i > 0; i--)
            {
                int j = _rng.Next(i + 1);
                var tmp = _bottles[i];
                _bottles[i] = _bottles[j];
                _bottles[j] = tmp;
            }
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

        private void BuildBottles(RectTransform root)
        {
            int count = _bottles.Count;
            float spacing = count > 7 ? 132f : 152f;
            float totalW = (count - 1) * spacing;
            for (int i = 0; i < count; i++)
            {
                int captured = i;
                float x = -totalW / 2f + i * spacing;
                var pos = new Vector2(x, -10f);
                _bottlePos.Add(pos);

                Button bottle = UiFactory.CreateButton(root,
                    "Bottle_" + i, "", 16,
                    new Color(0.85f, 0.92f, 1f, 0.14f),
                    () => OnBottle(captured));
                RectTransform rt = bottle.GetComponent<RectTransform>();
                Place(rt, pos.x, pos.y, 104, 330);
                _bottleRts.Add(rt);
                RealFx.AddShadow(rt, 0.9f);

                // 병 목/입구
                RectTransform neck = UiFactory.CreatePanel(rt, "Neck",
                    new Color(0.85f, 0.92f, 1f, 0.35f));
                Place(neck, 0, 158, 62, 22);
                neck.GetComponent<Image>().raycastTarget = false;
                // 유리 반사
                RectTransform gloss = UiFactory.CreatePanel(rt, "Gloss",
                    new Color(1f, 1f, 1f, 0.20f));
                Place(gloss, -32, 10, 16, 290);
                gloss.GetComponent<Image>().raycastTarget = false;

                var layers = new Image[Capacity];
                for (int k = 0; k < Capacity; k++)
                {
                    RectTransform layer = UiFactory.CreatePanel(rt,
                        "Layer_" + k, Color.white);
                    Place(layer, 0, -118 + k * 72, 86, 68);
                    Image img = layer.GetComponent<Image>();
                    img.raycastTarget = false;
                    layers[k] = img;
                    // 층 위 거품/광택
                    RectTransform shine = UiFactory.CreatePanel(layer,
                        "Shine", new Color(1f, 1f, 1f, 0.28f));
                    Place(shine, 0, 24, 86, 12);
                    shine.GetComponent<Image>().raycastTarget = false;
                }
                _layerImages.Add(layers);

                Text seal = UiFactory.CreateText(rt, "Seal", "✔", 44,
                    new Color(0.45f, 1f, 0.55f),
                    TextAnchor.MiddleCenter);
                Place(seal.rectTransform, 0, 196, 80, 52);
                seal.raycastTarget = false;
                _sealLabels.Add(seal);
            }
        }

        // ---------- 플레이 ----------

        private void OnBottle(int i)
        {
            if (!_started || _applied || _animating) return;
            if (_selected < 0)
            {
                if (_bottles[i].Count == 0 || IsComplete(i))
                {
                    RealFx.Shake(_bottleRts[i], 5f, 0.25f);
                    Sfx("thud");
                    return;
                }
                _selected = i;
                Sfx("chime");
                RefreshAll();
                return;
            }
            if (_selected == i)
            {
                _selected = -1;
                RefreshAll();
                return;
            }
            int from = _selected;
            _selected = -1;
            if (!CanPour(from, i))
            {
                _statusText.text = L.Get("juice_cannot");
                RealFx.Shake(_bottleRts[i], 6f, 0.3f);
                Sfx("thud");
                RefreshAll();
                return;
            }
            Pour(from, i);
        }

        private bool CanPour(int from, int to)
        {
            if (_bottles[from].Count == 0) return false;
            if (_bottles[to].Count >= Capacity) return false;
            if (IsComplete(from)) return false;
            if (_bottles[to].Count == 0) return true;
            return TopColor(from) == TopColor(to);
        }

        private void Pour(int from, int to)
        {
            _history.Push(Serialize());
            int color = TopColor(from);
            int amount = Math.Min(TopRun(from),
                Capacity - _bottles[to].Count);
            _moves++;
            _animating = true;
            RectTransform root = GetComponent<RectTransform>();
            RectTransform fromRt = _bottleRts[from];
            Vector2 fromPos = _bottlePos[from];
            Vector2 toPos = _bottlePos[to];
            float dir = toPos.x >= fromPos.x ? 1f : -1f;
            // 병을 들어 기울이고 색 줄기를 붓는 연출
            RealFx.Tween(fromRt, 0.55f, 0f, k =>
            {
                if (fromRt == null) return false;
                float lift = Mathf.Sin(k * Mathf.PI);
                fromRt.anchoredPosition = new Vector2(
                    fromPos.x + (toPos.x - fromPos.x) * 0.55f * lift,
                    fromPos.y + 150f * lift);
                fromRt.localRotation = Quaternion.Euler(
                    0f, 0f, -dir * 52f * lift);
                return true;
            }, () =>
            {
                if (fromRt != null)
                {
                    fromRt.anchoredPosition = fromPos;
                    fromRt.localRotation = Quaternion.identity;
                }
            });
            for (int d = 0; d < 6; d++)
            {
                int capturedD = d;
                RealFx.ArcFlight(root, RealFx.SphereSprite(),
                    Palette[color],
                    new Vector2((fromPos.x + toPos.x) / 2f,
                        fromPos.y + 300f),
                    new Vector2(toPos.x, toPos.y + 150f),
                    20f, 30f, 0.38f + capturedD * 0.05f, null, 0f);
            }
            Sfx("splash");
            RealFx.Tween(root, 0.01f, 0.42f, k => true, () =>
            {
                for (int k = 0; k < amount; k++)
                {
                    _bottles[from].RemoveAt(_bottles[from].Count - 1);
                    _bottles[to].Add(color);
                }
                _animating = false;
                MinigameFx.Splash(root,
                    new Vector2(toPos.x, toPos.y + 120f),
                    Palette[color], false);
                if (IsComplete(to))
                {
                    Sfx("chime");
                    MinigameFx.Burst(root,
                        new Vector2(toPos.x, toPos.y + 190f),
                        Palette[color], 22, 320f);
                    MinigameFx.RingPulse(root,
                        new Vector2(toPos.x, toPos.y + 40f),
                        Palette[color], 170f);
                    MinigameFx.FloatingText(root,
                        new Vector2(toPos.x, toPos.y + 230f),
                        L.F("juice_complete_bottle",
                            L.Get(ColorKeys[color])),
                        Palette[color], 26);
                    RealFx.ZoomPulse(_bottleRts[to], 1.12f, 0.4f);
                }
                RefreshAll();
                if (CompletedCount() >= _colorCount) FinishAll();
            });
            RefreshAll();
        }

        private void OnHint()
        {
            if (!_started || _applied || _animating) return;
            if (_hintsLeft <= 0)
            {
                _statusText.text = L.Get("juice_no_hint");
                return;
            }
            int from, to;
            if (!FindHint(out from, out to))
            {
                _statusText.text = L.Get("juice_no_move");
                return;
            }
            _hintsLeft--;
            _selected = from;
            _statusText.text = L.F("juice_hint_move",
                from + 1, to + 1);
            RealFx.ZoomPulse(_bottleRts[from], 1.16f, 0.5f);
            RealFx.ZoomPulse(_bottleRts[to], 1.16f, 0.5f);
            MinigameFx.Tracer(GetComponent<RectTransform>(),
                _bottlePos[from] + new Vector2(0f, 200f),
                _bottlePos[to] + new Vector2(0f, 200f),
                UiFactory.Accent);
            Sfx("chime");
            RefreshAll();
        }

        /// <summary>완성에 가까운 이동을 우선 추천합니다.</summary>
        private bool FindHint(out int bestFrom, out int bestTo)
        {
            bestFrom = -1; bestTo = -1;
            int bestScore = -1;
            for (int f = 0; f < _bottles.Count; f++)
            for (int t = 0; t < _bottles.Count; t++)
            {
                if (f == t || !CanPour(f, t)) continue;
                int color = TopColor(f);
                int amount = Math.Min(TopRun(f),
                    Capacity - _bottles[t].Count);
                int score = amount * 10;
                if (_bottles[t].Count + amount >= Capacity &&
                    AllSame(t, color)) score += 100; // 완성
                if (_bottles[f].Count == amount &&
                    _bottles[t].Count == 0) score -= 50; // 무의미 이동
                if (_bottles[t].Count > 0) score += 20;
                if (RevealsNewColor(f, amount)) score += 15;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestFrom = f; bestTo = t;
                }
            }
            return bestFrom >= 0 && bestScore > -40;
        }

        private bool AllSame(int bottle, int color)
        {
            foreach (int c in _bottles[bottle])
                if (c != color) return false;
            return true;
        }

        private bool RevealsNewColor(int bottle, int amount)
        {
            int idx = _bottles[bottle].Count - amount - 1;
            return idx >= 0 &&
                _bottles[bottle][idx] != TopColor(bottle);
        }

        private void OnUndo()
        {
            if (!_started || _applied || _animating) return;
            if (_history.Count == 0 || _undosLeft <= 0)
            {
                _statusText.text = L.Get("juice_no_undo");
                return;
            }
            _undosLeft--;
            Deserialize(_history.Pop());
            _selected = -1;
            Sfx("whoosh");
            RefreshAll();
        }

        private string Serialize()
        {
            var parts = new List<string>();
            foreach (var bottle in _bottles)
                parts.Add(string.Join(",", bottle.ConvertAll(
                    c => c.ToString()).ToArray()));
            return string.Join(";", parts.ToArray());
        }

        private void Deserialize(string data)
        {
            _bottles.Clear();
            foreach (string part in data.Split(';'))
            {
                var bottle = new List<int>();
                if (!string.IsNullOrEmpty(part))
                    foreach (string s in part.Split(','))
                        bottle.Add(int.Parse(s));
                _bottles.Add(bottle);
            }
        }

        // ---------- 정산 ----------

        private float Score()
        {
            float done = _colorCount > 0
                ? (float)CompletedCount() / _colorCount : 0f;
            float efficiency = _moves <= 0 ? 1f
                : Mathf.Clamp01(1.15f - _moves /
                    (float)(_colorCount * 14));
            return Mathf.Clamp01(done * 0.85f +
                done * efficiency * 0.15f);
        }

        private void FinishAll()
        {
            RectTransform root = GetComponent<RectTransform>();
            MinigameFx.Flash(root, new Color(1f, 0.9f, 0.5f), 0.35f);
            MinigameFx.CoinRain(root, 36);
            Sfx("coin");
            Settle(Score());
        }

        /// <summary>뒤로: 시작 전 취소, 진행 중이면 완료분 정산.</summary>
        private void OnBack()
        {
            if (_applied || _moves == 0) { Close(); return; }
            Settle(GameState.PassScore(Score(), _politics));
        }

        private bool _autoShown;
        private void OnPass()
        {
            if (_applied) return;
            if (_moves > 0)
            {
                Settle(GameState.PassScore(Score(), _politics));
                return;
            }
            if (_autoShown) { PassAuto(); return; }
            _autoShown = true;
            Officer ex = _state != null && _city != null
                ? DialogueLines.Executor(_state, _city, "politics")
                : null;
            AutoProgressView.Show(GetComponent<RectTransform>(),
                L.Get("cmd_develop"), ex, _politics,
                L.Get("auto_cap_pass"), "🏗", PassAuto);
        }

        private void PassAuto()
        {
            if (_applied) return;
            _applied = true;
            _started = true;
            if (_introPanel != null)
                _introPanel.gameObject.SetActive(false);
            _resultMsg = _state != null && _city != null
                ? _state.PassMinigame(_state.PlayerFactionId,
                    _city.id, GameState.CityCommand.Develop, _rng)
                : null;
            ShowResult();
        }

        private void Settle(float score)
        {
            if (_applied) return;
            _applied = true;
            _resultMsg = _state != null && _city != null
                ? _state.ApplyJuiceSortResult(_state.PlayerFactionId,
                    _city.id, CompletedCount(), _colorCount, score, _rng)
                : null;
            ShowResult();
        }

        private void ShowResult()
        {
            _statusText.text = (_resultMsg ?? "") + " · " +
                L.F("grade_label", L.Get(GameState.GradeKey(
                    GameState.GradeOf(Score()))));
            _hintButton.gameObject.SetActive(false);
            _undoButton.gameObject.SetActive(false);
            _passButton.gameObject.SetActive(false);
            _closeButton.gameObject.SetActive(true);
            RefreshAll();
        }

        private void Close()
        {
            string msg = _resultMsg;
            UiTransitions.PopOutAndDestroy(gameObject);
            if (_onComplete != null) _onComplete(msg);
        }

        // ---------- 표시 ----------

        private int TopColor(int bottle)
        {
            var b = _bottles[bottle];
            return b.Count > 0 ? b[b.Count - 1] : -1;
        }

        private int TopRun(int bottle)
        {
            var b = _bottles[bottle];
            if (b.Count == 0) return 0;
            int color = b[b.Count - 1];
            int run = 0;
            for (int i = b.Count - 1; i >= 0 && b[i] == color; i--)
                run++;
            return run;
        }

        private bool IsComplete(int bottle)
        {
            var b = _bottles[bottle];
            if (b.Count < Capacity) return false;
            foreach (int c in b)
                if (c != b[0]) return false;
            return true;
        }

        private int CompletedCount()
        {
            int done = 0;
            for (int i = 0; i < _bottles.Count; i++)
                if (IsComplete(i)) done++;
            return done;
        }

        private void RefreshAll()
        {
            for (int i = 0; i < _bottles.Count; i++)
            {
                for (int k = 0; k < Capacity; k++)
                {
                    Image img = _layerImages[i][k];
                    if (k < _bottles[i].Count)
                    {
                        img.gameObject.SetActive(true);
                        img.color = Palette[_bottles[i][k]];
                    }
                    else img.gameObject.SetActive(false);
                }
                _sealLabels[i].gameObject.SetActive(IsComplete(i));
                Vector2 basePos = _bottlePos[i];
                if (!_animating)
                    _bottleRts[i].anchoredPosition =
                        basePos + (i == _selected
                            ? new Vector2(0f, 42f) : Vector2.zero);
                _bottleRts[i].localScale =
                    i == _selected
                        ? new Vector3(1.08f, 1.08f, 1f) : Vector3.one;
            }
            if (!_applied)
                _statusText.text = _selected >= 0
                    ? L.F("juice_hint_pour", _selected + 1)
                    : L.Get("juice_hint_pick");
            _infoText.text = L.F("juice_info",
                CompletedCount(), _colorCount, _moves,
                _hintsLeft, _undosLeft, _politics);
            if (_hintButton != null)
                _hintButton.interactable =
                    _started && !_applied && _hintsLeft > 0;
            if (_undoButton != null)
                _undoButton.interactable = _started && !_applied &&
                    _undosLeft > 0 && _history.Count > 0;
        }

        private static void Sfx(string name)
        {
            SoundManager.Ensure().PlaySfx(name);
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
