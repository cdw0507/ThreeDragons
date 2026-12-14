using System;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 탐색 슬롯머신 미니게임. 자동탐색 구독이 켜져 있으면 수치로만
    /// 재야 장수 목격/발견 확률이 유지되고, 수동 탐색을 고를 때만
    /// 이 화면이 열립니다.
    ///
    /// 같은 무늬가 많이 겹칠수록 개인돈을 많이 따고, 돈을 많이 딸수록
    /// 구경꾼이 더 모여듭니다. 구경꾼이 많을수록 그중에서 재야 인물을
    /// 만날 확률이 오릅니다(연고지가 이 도시/지역에 가까울수록 우선).
    /// 개인돈 베팅으로 추가 플레이를 할 수 있습니다. 성과 등급에 따라
    /// 공적과 지력 경험치가 쌓입니다.
    /// </summary>
    public class SearchSlotView : MonoBehaviour
    {
        private static readonly string[] Symbols =
            { "용", "호", "봉", "귀", "금", "쌀" };

        private GameState _state;
        private City _city;
        private Action<string> _onComplete;
        private readonly System.Random _rng = new System.Random();

        private Officer _executor;
        private int _spinsLeft = 3;
        private int _bet = 10;
        private int _crowd = 5;
        private int _totalWon;
        private int _bestMatch;
        private bool _applied;

        private Text _status;
        private Text _info;
        private readonly Text[] _reels = new Text[3];
        private Button _spinButton;
        private Button _extraButton;
        private Button _finishButton;

        public static SearchSlotView Show(RectTransform parent,
            GameState state, City city, Action<string> onComplete)
        {
            GameObject go = new GameObject("SearchSlot",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SearchSlotView view = go.AddComponent<SearchSlotView>();
            view.Build(state, city, onComplete);
            return view;
        }

        private void Build(GameState state, City city,
            Action<string> onComplete)
        {
            _state = state;
            _city = city;
            _onComplete = onComplete;
            _executor = _state.BestOfficerForCommand(_city.id,
                _state.PlayerFactionId, GameState.CityCommand.Search);

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.09f, 0.07f, 0.12f, 0.98f);

            Text title = UiFactory.CreateText(root, "Title",
                L.F("slot_title", L.Name(_city)), 28, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 322, 1000, 38);

            Text intro = UiFactory.CreateText(root, "Intro",
                L.F("slot_intro",
                    GameState.CommandCost(GameState.CityCommand.Search)),
                17, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(intro.rectTransform, 0, 262, 1120, 56);

            for (int i = 0; i < 3; i++)
            {
                RectTransform cell = UiFactory.CreatePanel(root,
                    "Reel_" + i, new Color(0.18f, 0.15f, 0.24f));
                Place(cell, (i - 1) * 220f, 120, 190, 170);
                _reels[i] = UiFactory.CreateText(cell, "Symbol", "?",
                    72, UiFactory.Accent, TextAnchor.MiddleCenter);
                Place(_reels[i].rectTransform, 0, 0, 190, 170);
            }

            _info = UiFactory.CreateText(root, "Info", "", 19,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_info.rectTransform, 0, 0, 1120, 32);
            _status = UiFactory.CreateText(root, "Status", "", 18,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(_status.rectTransform, 0, -42, 1120, 32);

            int[] bets = { 10, 30, 50 };
            for (int i = 0; i < bets.Length; i++)
            {
                int captured = bets[i];
                Button betButton = UiFactory.CreateButton(root,
                    "Bet_" + captured,
                    L.F("slot_bet", captured), 16, UiFactory.PanelLight,
                    () => { _bet = captured; RefreshInfo(); });
                Place(betButton.GetComponent<RectTransform>(),
                    (i - 1) * 200f, -110, 180, 44);
            }

            _spinButton = UiFactory.CreateButton(root, "Spin",
                L.Get("slot_spin"), 20, UiFactory.Accent, Spin);
            Place(_spinButton.GetComponent<RectTransform>(),
                -220, -190, 400, 54);
            _extraButton = UiFactory.CreateButton(root, "Extra",
                L.Get("slot_extra"), 17, UiFactory.PanelLight, ExtraSpin);
            Place(_extraButton.GetComponent<RectTransform>(),
                220, -190, 400, 54);
            _finishButton = UiFactory.CreateButton(root, "Finish",
                L.Get("minigame_pass_auto"), 18, UiFactory.PanelLight, Finish);
            Place(_finishButton.GetComponent<RectTransform>(),
                0, -268, 460, 50);

            RefreshInfo();
        }

        private void RefreshInfo()
        {
            int gold = _executor != null
                ? _state.PersonalGoldOf(_executor.id) : 0;
            _info.text = L.F("slot_info",
                _executor != null ? L.Name(_executor) : "-",
                gold, _bet, _spinsLeft, _crowd, _totalWon);
        }

        private void Spin()
        {
            if (_applied || _spinsLeft <= 0) return;
            if (_executor == null ||
                !_state.SpendPersonalGold(_executor.id, _bet))
            {
                _status.text = L.Get("life_no_personal_gold");
                return;
            }
            _spinsLeft--;
            int[] result = new int[3];
            for (int i = 0; i < 3; i++)
            {
                result[i] = _rng.Next(Symbols.Length);
                _reels[i].text = Symbols[result[i]];
            }
            int match = 1;
            if (result[0] == result[1] && result[1] == result[2])
                match = 3;
            else if (result[0] == result[1] || result[1] == result[2] ||
                     result[0] == result[2])
                match = 2;
            _bestMatch = Math.Max(_bestMatch, match);
            int payout = 0;
            int crowdGain = 2;
            if (match == 3)
            {
                payout = _bet * 10;
                crowdGain = 30 + _bet / 2;
            }
            else if (match == 2)
            {
                payout = _bet * 2;
                crowdGain = 10 + _bet / 5;
            }
            if (payout > 0)
            {
                _state.AddPersonalGold(_executor.id, payout);
                _totalWon += payout - _bet;
            }
            else _totalWon -= _bet;
            _crowd += crowdGain;
            _status.text = match == 3
                ? L.F("slot_jackpot", payout, crowdGain)
                : match == 2
                    ? L.F("slot_pair", payout, crowdGain)
                    : L.F("slot_miss", crowdGain);
            RefreshInfo();
        }

        private void ExtraSpin()
        {
            if (_applied || _executor == null) return;
            if (!_state.SpendPersonalGold(_executor.id, 20))
            {
                _status.text = L.Get("life_no_personal_gold");
                return;
            }
            _spinsLeft++;
            _status.text = L.Get("slot_extra_bought");
            RefreshInfo();
        }

        private void Finish()
        {
            if (_applied)
            {
                Close(null);
                return;
            }
            _applied = true;
            string msg;
            float score;
            if (_spinsLeft >= 3 && _totalWon == 0)
            {
                // 시작 전 패스: 자동 수색 명령으로 처리
                score = GameState.MinigamePassScore;
                msg = _state.PassMinigame(_state.PlayerFactionId,
                    _city.id, GameState.CityCommand.Search, _rng);
            }
            else
            {
                // 도중 패스: 자동 성과 수준 하한 보장
                _crowd = Math.Max(_crowd, 45);
                score = GameState.PassScore(Mathf.Clamp01(
                    _crowd / 120f +
                    (_bestMatch >= 3 ? 0.3f
                        : _bestMatch == 2 ? 0.15f : 0f)));
                msg = _state.ApplySearchSlotResult(
                    _state.PlayerFactionId, _city.id, _crowd, score,
                    _rng);
            }
            _status.text = (msg ?? L.Get("slot_cannot")) + " · " +
                L.Get(GameState.GradeKey(GameState.GradeOf(score)));
            _spinButton.gameObject.SetActive(false);
            _extraButton.gameObject.SetActive(false);
            _finishButton.GetComponentInChildren<Text>().text =
                L.Get("confirm");
            _applied = true;
            // 확인 버튼을 다시 누르면 닫힙니다
            _finishButton.onClick.RemoveAllListeners();
            _finishButton.onClick.AddListener(() => Close(msg));
            RefreshInfo();
        }

        private void Close(string msg)
        {
            if (_onComplete != null) _onComplete(msg);
            Destroy(gameObject);
        }

        private static void Place(RectTransform rt, float x, float y,
            float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
    }
}
