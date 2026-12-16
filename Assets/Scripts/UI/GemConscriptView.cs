using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 징병 미니게임 (보석 슈팅 / bubble shooter).
    /// 아래 대포에서 보석을 쏘아 같은 색 3개 이상 연결하면
    /// 보석이 떨어지며 병사 토큰으로 변해 아래 병영으로 행진합니다.
    /// 병사 수만큼 징병 병력이 늘고 민심은 기존 규칙대로
    /// 떨어지되, 매력이 높으면 덜 떨어집니다. 통솔이 높으면
    /// 발사 횟수와 조준선이 늘어납니다. 패스는 자동 징병,
    /// 뒤로는 현재 병사 수 정산입니다.
    /// </summary>
    public class GemConscriptView : MonoBehaviour
    {
        private const int Cols = 11;
        private const int Rows = 9;
        private const float Cell = 56f;
        private const float BoardTop = 252f;
        private static readonly Vector2 CannonPos =
            new Vector2(0f, -248f);
        private static readonly Vector2 BarracksPos =
            new Vector2(430f, -262f);

        private static readonly Color[] Palette =
        {
            new Color(0.92f, 0.28f, 0.32f), // 루비
            new Color(0.30f, 0.62f, 0.98f), // 사파이어
            new Color(0.35f, 0.85f, 0.45f), // 에메랄드
            new Color(0.98f, 0.80f, 0.25f), // 토파즈
            new Color(0.70f, 0.42f, 0.95f), // 자수정
        };

        private GameState _state;
        private City _city;
        private CityState _cs;
        private Action<string> _onComplete;
        private readonly System.Random _rng = new System.Random();

        private int _leadership = 50;
        private int _charm = 50;
        private int _colorCount = 4;
        private int _shotsLeft;
        private int _shotsTotal;
        private int _soldiers;
        private int _shotsFired;
        private bool _started;
        private bool _applied;
        private string _resultMsg;

        private readonly int[,] _grid = new int[Rows, Cols];
        private readonly Image[,] _gemImages = new Image[Rows, Cols];
        private readonly RectTransform[,] _gemRts =
            new RectTransform[Rows, Cols];
        private int _currentColor;
        private int _nextColor;
        private float _aimAngle = 90f; // 도, 90=위
        private bool _flying;
        private Vector2 _projPos;
        private Vector2 _projVel;
        private int _projColor;
        private RectTransform _projRt;
        private RectTransform _cannonRt;
        private Image _currentGemImg;
        private Image _nextGemImg;
        private readonly List<RectTransform> _aimDots =
            new List<RectTransform>();
        private Text _statusText;
        private Text _infoText;
        private RectTransform _introPanel;
        private Button _passButton;
        private Button _closeButton;

        public static GemConscriptView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("GemConscript",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            GemConscriptView view = go.AddComponent<GemConscriptView>();
            Officer speaker =
                DialogueLines.Executor(state, city, "leadership");
            Action<string> wrapped = msg =>
            {
                bool good = msg != null &&
                    (msg.Contains("완료") || msg.Contains("성공") ||
                     msg.Contains("대박") || msg.Contains("complete") ||
                     msg.Contains("징병"));
                DialogueScroll.ShowContext(parent,
                    good ? "result_good" : "result_bad", speaker,
                    () => { if (onComplete != null) onComplete(msg); });
            };
            view.Build(state, city, wrapped);
            DialogueScroll.ShowContext(parent, "conscript", speaker);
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
                    _state.PlayerFactionId, GameState.CityCommand.Conscript)
                : null;
            if (executor != null)
            {
                _leadership = Mathf.RoundToInt(
                    _state.ManualStat(executor, "leadership"));
                _charm = Mathf.RoundToInt(
                    _state.ManualStat(executor, "charm"));
            }
            _colorCount = _leadership >= 85 ? 5 : 4;
            _shotsTotal = 12 + _leadership / 12;
            _shotsLeft = _shotsTotal;
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++) _grid[r, c] = -1;
            // 위 5줄에 보석 배치 (같은 색 덩어리가 생기게)
            for (int r = 0; r < 5; r++)
                for (int c = 0; c < Cols; c++)
                {
                    if (c > 0 && _rng.Next(100) < 45)
                        _grid[r, c] = _grid[r, c - 1];
                    else if (r > 0 && _rng.Next(100) < 30)
                        _grid[r, c] = _grid[r - 1, c];
                    else _grid[r, c] = _rng.Next(_colorCount);
                }
            _currentColor = _rng.Next(_colorCount);
            _nextColor = _rng.Next(_colorCount);

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.9f, CommandKind.Management);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.09f, 0.11f, 0.18f, 0.98f);
            MinigameFx.SparkleField(root, new Color(1f, 0.85f, 0.4f), 24);

            Text title = UiFactory.CreateText(root, "Title",
                L.F("gem_title", _city != null ? L.Name(_city) : "",
                    _cs != null ? _cs.Troops : 0),
                28, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 326, 1000, 38);
            _statusText = UiFactory.CreateText(root, "Status",
                L.Get("gem_hint_aim"), 19, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            Place(_statusText.rectTransform, 0, 292, 1120, 30);
            _infoText = UiFactory.CreateText(root, "Info", "", 17,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(_infoText.rectTransform, 0, -326, 1120, 26);

            // 보드 프레임
            RectTransform frame = UiFactory.CreatePanel(root, "Frame",
                new Color(0.16f, 0.18f, 0.30f, 0.85f));
            Place(frame, 0, 28, Cols * Cell + 36f, Rows * Cell * 0.92f);
            frame.GetComponent<Image>().raycastTarget = false;

            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    RectTransform gem = UiFactory.CreatePanel(root,
                        "Gem_" + r + "_" + c, Color.white);
                    Image img = gem.GetComponent<Image>();
                    img.sprite = MinigameFx.DiamondSprite();
                    img.raycastTarget = false;
                    Place(gem, CellPos(r, c).x, CellPos(r, c).y,
                        52, 52);
                    _gemRts[r, c] = gem;
                    _gemImages[r, c] = img;
                }

            // 병영
            RectTransform barracks = UiFactory.CreatePanel(root,
                "Barracks", new Color(0.35f, 0.28f, 0.18f, 0.95f));
            Place(barracks, BarracksPos.x, BarracksPos.y, 170, 86);
            barracks.GetComponent<Image>().raycastTarget = false;
            Text barracksLabel = UiFactory.CreateText(barracks,
                "Label", L.Get("gem_barracks"), 20,
                UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(barracksLabel.rectTransform, 0, 8, 160, 30);
            RectTransform flag = UiFactory.CreatePanel(barracks,
                "Flag", new Color(0.85f, 0.30f, 0.30f));
            flag.GetComponent<Image>().sprite = MinigameFx.FlagSprite();
            flag.GetComponent<Image>().raycastTarget = false;
            Place(flag, -58, 34, 44, 44);

            // 조준 점선 (통솔 높을수록 길게)
            int dots = 6 + _leadership / 8;
            for (int i = 0; i < dots; i++)
            {
                RectTransform dot = UiFactory.CreatePanel(root,
                    "Aim_" + i, new Color(1f, 1f, 1f, 0.55f));
                dot.GetComponent<Image>().sprite =
                    RealFx.SphereSprite();
                dot.GetComponent<Image>().raycastTarget = false;
                Place(dot, 0, 0, 10, 10);
                _aimDots.Add(dot);
            }

            // 대포
            _cannonRt = UiFactory.CreatePanel(root, "Cannon",
                new Color(0.45f, 0.36f, 0.22f));
            _cannonRt.GetComponent<Image>().raycastTarget = false;
            Place(_cannonRt, CannonPos.x, CannonPos.y, 34, 86);
            _cannonRt.pivot = new Vector2(0.5f, 0.15f);
            RectTransform baseRt = UiFactory.CreatePanel(root,
                "CannonBase", new Color(0.30f, 0.24f, 0.16f));
            baseRt.GetComponent<Image>().raycastTarget = false;
            Place(baseRt, CannonPos.x, CannonPos.y - 26f, 96, 44);
            _currentGemImg = MakeGemIcon(root, CannonPos, 54);
            _nextGemImg = MakeGemIcon(root,
                CannonPos + new Vector2(-110f, -18f), 38);
            Text nextLabel = UiFactory.CreateText(root, "Next",
                L.Get("gem_next"), 15, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            Place(nextLabel.rectTransform, CannonPos.x - 110f,
                CannonPos.y + 26f, 90, 22);

            _passButton = UiFactory.CreateButton(root, "Pass",
                L.Get("minigame_pass_auto"), 17, UiFactory.PanelLight,
                OnPass);
            Place(_passButton.GetComponent<RectTransform>(),
                -430, -262, 240, 46);
            _closeButton = UiFactory.CreateButton(root, "Close",
                L.Get("confirm"), 18, UiFactory.Accent, Close);
            Place(_closeButton.GetComponent<RectTransform>(),
                0, -262, 300, 46);
            _closeButton.gameObject.SetActive(false);

            UiFactory.CreateBackButton(root, OnBack);
            BuildIntro(root);
            RefreshAll();
        }

        private Image MakeGemIcon(RectTransform root, Vector2 pos,
            float size)
        {
            RectTransform rt = UiFactory.CreatePanel(root, "GemIcon",
                Color.white);
            Image img = rt.GetComponent<Image>();
            img.sprite = MinigameFx.DiamondSprite();
            img.raycastTarget = false;
            Place(rt, pos.x, pos.y, size, size);
            return img;
        }

        private void BuildIntro(RectTransform root)
        {
            _introPanel = UiFactory.CreatePanel(root, "Intro",
                new Color(0.13f, 0.14f, 0.24f, 0.97f));
            Place(_introPanel, 0, 0, 840, 400);
            Text body = UiFactory.CreateText(_introPanel, "IntroBody",
                L.F("gem_intro",
                    GameState.CommandCost(
                        GameState.CityCommand.Conscript),
                    _shotsTotal, _leadership, _charm),
                19, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(body.rectTransform, 0, 74, 760, 210);
            Button start = UiFactory.CreateButton(_introPanel, "Start",
                L.Get("gem_start"), 20, UiFactory.Accent, () =>
                {
                    _introPanel.gameObject.SetActive(false);
                    _started = true;
                    Sfx("drum");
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

        private Vector2 CellPos(int r, int c)
        {
            float x = (c - (Cols - 1) / 2f) * Cell +
                (r % 2 == 1 ? Cell * 0.5f : 0f);
            float y = BoardTop - r * (Cell * 0.88f);
            return new Vector2(x, y);
        }

        // ---------- 플레이 ----------

        private void Update()
        {
            if (!_started || _applied) return;
            if (Input.GetKey(KeyCode.LeftArrow) ||
                Input.GetKey(KeyCode.A))
                _aimAngle = Mathf.Min(160f, _aimAngle + 90f *
                    Time.deltaTime);
            if (Input.GetKey(KeyCode.RightArrow) ||
                Input.GetKey(KeyCode.D))
                _aimAngle = Mathf.Max(20f, _aimAngle - 90f *
                    Time.deltaTime);
            Vector2 local;
            RectTransform root = GetComponent<RectTransform>();
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    root, Input.mousePosition, null, out local) &&
                local.y > CannonPos.y + 30f)
            {
                Vector2 d = local - CannonPos;
                float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                if (ang > 0f)
                    _aimAngle = Mathf.Clamp(ang, 20f, 160f);
            }
            if (!_flying && _shotsLeft > 0 &&
                (Input.GetMouseButtonDown(0) &&
                 local.y > -190f ||
                 Input.GetKeyDown(KeyCode.Space)))
                Fire();
            if (_flying) StepProjectile();
            UpdateAim();
        }

        private void UpdateAim()
        {
            if (_cannonRt != null)
                _cannonRt.localRotation = Quaternion.Euler(
                    0f, 0f, _aimAngle - 90f);
            Vector2 dir = Dir();
            for (int i = 0; i < _aimDots.Count; i++)
            {
                bool show = _started && !_applied && !_flying &&
                    _shotsLeft > 0;
                _aimDots[i].gameObject.SetActive(show);
                if (show)
                    _aimDots[i].anchoredPosition = CannonPos +
                        dir * (70f + i * 34f);
            }
        }

        private Vector2 Dir()
        {
            float rad = _aimAngle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
        }

        private void Fire()
        {
            _shotsLeft--;
            _shotsFired++;
            _flying = true;
            _projColor = _currentColor;
            _currentColor = _nextColor;
            _nextColor = _rng.Next(_colorCount);
            _projPos = CannonPos + Dir() * 60f;
            _projVel = Dir() * 820f;
            RectTransform root = GetComponent<RectTransform>();
            _projRt = UiFactory.CreatePanel(root, "Projectile",
                Palette[_projColor]);
            Image img = _projRt.GetComponent<Image>();
            img.sprite = MinigameFx.DiamondSprite();
            img.raycastTarget = false;
            Place(_projRt, _projPos.x, _projPos.y, 52, 52);
            Sfx("whoosh");
            RealFx.Shake(_cannonRt, 4f, 0.2f);
            RefreshAll();
        }

        private void StepProjectile()
        {
            _projPos += _projVel * Time.deltaTime;
            float wall = Cols * Cell / 2f;
            if (_projPos.x < -wall || _projPos.x > wall)
            {
                _projPos.x = Mathf.Clamp(_projPos.x, -wall, wall);
                _projVel.x = -_projVel.x;
                Sfx("tick");
            }
            if (_projRt != null)
            {
                _projRt.anchoredPosition = _projPos;
                _projRt.Rotate(0f, 0f, 360f * Time.deltaTime);
            }
            bool hitTop = _projPos.y >= BoardTop;
            bool hitGem = false;
            for (int r = 0; r < Rows && !hitGem; r++)
                for (int c = 0; c < Cols; c++)
                    if (_grid[r, c] >= 0 &&
                        Vector2.Distance(_projPos, CellPos(r, c)) < 48f)
                    { hitGem = true; break; }
            if (hitTop || hitGem) Stick();
        }

        private void Stick()
        {
            _flying = false;
            if (_projRt != null) Destroy(_projRt.gameObject);
            // 가장 가까운 빈 칸에 붙입니다.
            int bestR = -1, bestC = -1;
            float bestDist = float.MaxValue;
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    if (_grid[r, c] >= 0) continue;
                    float d = Vector2.Distance(_projPos, CellPos(r, c));
                    if (d < bestDist)
                    { bestDist = d; bestR = r; bestC = c; }
                }
            if (bestR < 0) { AfterShot(0); return; }
            _grid[bestR, bestC] = _projColor;
            Sfx("thud");
            List<Vector2Int> group = Connected(bestR, bestC, true);
            int popped = 0;
            if (group.Count >= 3)
            {
                popped = group.Count;
                foreach (Vector2Int p in group)
                {
                    _grid[p.x, p.y] = -1;
                    SpawnSoldier(CellPos(p.x, p.y), _projColor);
                }
                // 천장과 끊긴 보석도 떨어져 병사가 됩니다.
                List<Vector2Int> falling = Disconnected();
                foreach (Vector2Int p in falling)
                {
                    int color = _grid[p.x, p.y];
                    _grid[p.x, p.y] = -1;
                    SpawnSoldier(CellPos(p.x, p.y), color);
                    popped++;
                }
                RectTransform root = GetComponent<RectTransform>();
                MinigameFx.Burst(root, CellPos(bestR, bestC),
                    Palette[_projColor], 18 + popped * 2, 340f);
                MinigameFx.FloatingText(root,
                    CellPos(bestR, bestC) + new Vector2(0f, 50f),
                    L.F("gem_soldiers_gain", popped),
                    Palette[_projColor], 26);
                Sfx("chime");
                _statusText.text = L.F("gem_match", popped);
            }
            else _statusText.text = L.Get("gem_no_match");
            AfterShot(popped);
        }

        private void AfterShot(int popped)
        {
            RefreshAll();
            if (BoardEmpty())
            {
                _statusText.text = L.Get("gem_clear");
                Finish();
            }
            else if (_shotsLeft <= 0) Finish();
        }

        private bool BoardEmpty()
        {
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                    if (_grid[r, c] >= 0) return false;
            return true;
        }

        private IEnumerable<Vector2Int> Neighbors(int r, int c)
        {
            int[] dr = { -1, -1, 0, 0, 1, 1 };
            int[] dcEven = { -1, 0, -1, 1, -1, 0 };
            int[] dcOdd = { 0, 1, -1, 1, 0, 1 };
            int[] dc = r % 2 == 0 ? dcEven : dcOdd;
            for (int i = 0; i < 6; i++)
            {
                int nr = r + dr[i], nc = c + dc[i];
                if (nr >= 0 && nr < Rows && nc >= 0 && nc < Cols)
                    yield return new Vector2Int(nr, nc);
            }
        }

        private List<Vector2Int> Connected(int r, int c, bool sameColor)
        {
            int color = _grid[r, c];
            var result = new List<Vector2Int>();
            var seen = new bool[Rows, Cols];
            var stack = new Stack<Vector2Int>();
            stack.Push(new Vector2Int(r, c));
            seen[r, c] = true;
            while (stack.Count > 0)
            {
                Vector2Int p = stack.Pop();
                result.Add(p);
                foreach (Vector2Int n in Neighbors(p.x, p.y))
                {
                    if (seen[n.x, n.y] || _grid[n.x, n.y] < 0) continue;
                    if (sameColor && _grid[n.x, n.y] != color) continue;
                    seen[n.x, n.y] = true;
                    stack.Push(n);
                }
            }
            return result;
        }

        private List<Vector2Int> Disconnected()
        {
            var anchored = new bool[Rows, Cols];
            var stack = new Stack<Vector2Int>();
            for (int c = 0; c < Cols; c++)
                if (_grid[0, c] >= 0)
                { anchored[0, c] = true; stack.Push(new Vector2Int(0, c)); }
            while (stack.Count > 0)
            {
                Vector2Int p = stack.Pop();
                foreach (Vector2Int n in Neighbors(p.x, p.y))
                    if (!anchored[n.x, n.y] && _grid[n.x, n.y] >= 0)
                    {
                        anchored[n.x, n.y] = true;
                        stack.Push(n);
                    }
            }
            var falling = new List<Vector2Int>();
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                    if (_grid[r, c] >= 0 && !anchored[r, c])
                        falling.Add(new Vector2Int(r, c));
            return falling;
        }

        /// <summary>떨어진 보석이 병사 토큰으로 변해 병영으로 행진.</summary>
        private void SpawnSoldier(Vector2 from, int color)
        {
            _soldiers++;
            RectTransform root = GetComponent<RectTransform>();
            RectTransform token = UiFactory.CreatePanel(root, "Soldier",
                Palette[Mathf.Clamp(color, 0, Palette.Length - 1)]);
            Image img = token.GetComponent<Image>();
            img.sprite = MinigameFx.FlagSprite();
            img.raycastTarget = false;
            Place(token, from.x, from.y, 40, 40);
            Vector2 mid = new Vector2(from.x, -196f);
            RealFx.Tween(token, 0.45f, 0f, k =>
            {
                if (token == null) return false;
                token.anchoredPosition = Vector2.Lerp(from, mid,
                    k * k);
                token.localRotation = Quaternion.Euler(
                    0f, 0f, Mathf.Sin(k * 12f) * 18f);
                return true;
            }, () =>
            {
                if (token == null) return;
                // 땅에 닿으면 병영까지 행진 (통통 튀며)
                Vector2 start = token.anchoredPosition;
                RealFx.Tween(token, 0.7f, 0f, k =>
                {
                    if (token == null) return false;
                    Vector2 p = Vector2.Lerp(start,
                        BarracksPos + new Vector2(-40f, 0f), k);
                    p.y += Mathf.Abs(Mathf.Sin(k * 18f)) * 12f;
                    token.anchoredPosition = p;
                    token.localRotation = Quaternion.identity;
                    return true;
                }, () =>
                {
                    if (token != null) Destroy(token.gameObject);
                    Sfx("tick");
                    RefreshAll();
                });
            });
        }

        // ---------- 정산 ----------

        private float Score()
        {
            return Mathf.Clamp01(_soldiers / 36f);
        }

        private void Finish()
        {
            if (_applied) return;
            RectTransform root = GetComponent<RectTransform>();
            if (Score() >= 0.7f)
            {
                MinigameFx.Flash(root, new Color(1f, 0.9f, 0.5f),
                    0.35f);
                MinigameFx.CoinRain(root, 30);
                Sfx("coin");
            }
            Settle(Score());
        }

        private void OnBack()
        {
            if (_applied || _shotsFired == 0) { Close(); return; }
            Settle(GameState.PassScore(Score(), _leadership));
        }

        private bool _autoShown;
        private void OnPass()
        {
            if (_applied) return;
            if (_shotsFired > 0)
            {
                Settle(GameState.PassScore(Score(), _leadership));
                return;
            }
            if (_autoShown) { PassAuto(); return; }
            _autoShown = true;
            Officer ex = _state != null && _city != null
                ? DialogueLines.Executor(_state, _city, "leadership")
                : null;
            AutoProgressView.Show(GetComponent<RectTransform>(),
                L.Get("cmd_conscript"), ex, _leadership,
                L.Get("auto_cap_pass"), "⚔", PassAuto);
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
                    _city.id, GameState.CityCommand.Conscript, _rng)
                : null;
            ShowResult();
        }

        private void Settle(float score)
        {
            if (_applied) return;
            _applied = true;
            _resultMsg = _state != null && _city != null
                ? _state.ApplyGemConscriptResult(
                    _state.PlayerFactionId, _city.id, _soldiers,
                    score, _rng)
                : null;
            ShowResult();
        }

        private void ShowResult()
        {
            _statusText.text = (_resultMsg ?? "") + " · " +
                L.F("grade_label", L.Get(GameState.GradeKey(
                    GameState.GradeOf(Score()))));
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

        private void RefreshAll()
        {
            for (int r = 0; r < Rows; r++)
                for (int c = 0; c < Cols; c++)
                {
                    bool has = _grid[r, c] >= 0;
                    _gemImages[r, c].gameObject.SetActive(has);
                    if (has)
                        _gemImages[r, c].color = Palette[_grid[r, c]];
                }
            if (_currentGemImg != null)
                _currentGemImg.color = Palette[_currentColor];
            if (_nextGemImg != null)
                _nextGemImg.color = Palette[_nextColor];
            _infoText.text = L.F("gem_info", _soldiers, _shotsLeft,
                _shotsTotal, _leadership, _charm);
            UpdateAim();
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
