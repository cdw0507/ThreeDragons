using System;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 주점 도박 화면. 개인돈을 벌 만한 할일로 슬롯/룰렛을 반복
    /// 플레이할 수 있습니다. 지력이 높을수록 유리한 결과가 나올
    /// 확률과 배당이 오릅니다. 따면 개인돈이 늘고 잃으면 줄어듭니다.
    /// 구경꾼이 모이면 재야 인물이 주점에 나타날 수 있습니다.
    /// 도박 중독 요소: 반복할수록 구경꾼과 유혹 문구가 늘고 5회마다
    /// 기력이 소모됩니다. 개인돈이 바닥나면 빚(최대 200, 충성도 -1,
    /// 딴 돈·월급에서 상환)을 빌리거나 그만둘 수 있습니다.
    /// 패스/그만두기 버튼은 항상 보입니다.
    /// </summary>
    public class TavernGamblingView : MonoBehaviour
    {
        private static readonly string[] Symbols =
            { "용", "호", "봉", "귀", "금", "쌀" };

        private GameState _state;
        private City _city;
        private Officer _gambler;
        private Action<string> _onClose;
        private readonly System.Random _rng = new System.Random();

        private bool _roulette;
        private int _bet = 30;
        private int _crowd = 5;
        private int _sessionPlays;
        private int _sessionNet;
        private int _lossStreak;

        private Text _infoText;
        private Text _resultText;
        private Text _displayText;
        private Button _borrowButton;

        public static TavernGamblingView Show(RectTransform parent,
            GameState state, City city, Officer gambler,
            Action<string> onClose)
        {
            GameObject go = new GameObject("TavernGambling",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TavernGamblingView view =
                go.AddComponent<TavernGamblingView>();
            view.Build(state, city, gambler, onClose);
            return view;
        }

        private void Build(GameState state, City city, Officer gambler,
            Action<string> onClose)
        {
            _state = state;
            _city = city;
            _gambler = gambler;
            _onClose = onClose;

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.07f, 0.10f, 0.98f);

            Text title = UiFactory.CreateText(root, "Title",
                L.F("gambling_title",
                    _city != null ? L.Name(_city) : ""),
                28, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 322, 1000, 38);

            _infoText = UiFactory.CreateText(root, "Info", "", 18,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_infoText.rectTransform, 0, 278, 1140, 30);

            _displayText = UiFactory.CreateText(root, "Display",
                "?  ?  ?", 64, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            Place(_displayText.rectTransform, 0, 175, 900, 100);

            _resultText = UiFactory.CreateText(root, "Result",
                L.Get("gambling_hint"), 18, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            Place(_resultText.rectTransform, 0, 95, 1120, 56);

            Button slotTab = UiFactory.CreateButton(root, "SlotTab",
                L.Get("gambling_slot"), 18, UiFactory.PanelLight, () =>
                {
                    _roulette = false;
                    _displayText.text = "?  ?  ?";
                    RefreshInfo();
                });
            Place(slotTab.GetComponent<RectTransform>(),
                -170, 35, 300, 46);
            Button rouletteTab = UiFactory.CreateButton(root,
                "RouletteTab", L.Get("gambling_roulette"), 18,
                UiFactory.PanelLight, () =>
                {
                    _roulette = true;
                    _displayText.text = "○";
                    RefreshInfo();
                });
            Place(rouletteTab.GetComponent<RectTransform>(),
                170, 35, 300, 46);

            int[] bets = { 10, 30, 50, 100 };
            for (int i = 0; i < bets.Length; i++)
            {
                int captured = bets[i];
                Button betButton = UiFactory.CreateButton(root,
                    "Bet_" + captured, L.F("gambling_bet", captured),
                    16, UiFactory.PanelLight, () =>
                    {
                        _bet = captured;
                        RefreshInfo();
                    });
                Place(betButton.GetComponent<RectTransform>(),
                    (i - 1.5f) * 190f, -35, 170, 44);
            }

            Button play = UiFactory.CreateButton(root, "Play",
                L.Get("gambling_play"), 21, UiFactory.Accent, Play);
            Place(play.GetComponent<RectTransform>(), -220, -115,
                400, 56);
            _borrowButton = UiFactory.CreateButton(root, "Borrow",
                L.Get("gambling_borrow"), 17,
                new Color(0.50f, 0.28f, 0.20f), Borrow);
            Place(_borrowButton.GetComponent<RectTransform>(),
                220, -115, 400, 56);

            Button quit = UiFactory.CreateButton(root, "Quit",
                L.Get("gambling_quit"), 19, UiFactory.PanelLight, Quit);
            Place(quit.GetComponent<RectTransform>(), 0, -205,
                520, 52);

            RefreshInfo();
        }

        private int Intelligence()
        {
            return _gambler != null
                ? _state.EffectiveIntelligence(_gambler) : 50;
        }

        private void Play()
        {
            if (_gambler == null) return;
            if (!_state.SpendPersonalGold(_gambler.id, _bet))
            {
                _resultText.text = L.Get("gambling_no_gold");
                RefreshInfo();
                return;
            }
            int payout = _roulette ? PlayRoulette() : PlaySlot();
            int net = payout - _bet;
            _sessionPlays++;
            _sessionNet += net;
            _lossStreak = net < 0 ? _lossStreak + 1 : 0;
            _crowd += net > 0 ? 6 + _bet / 10 : 2;
            string crowdMsg = _state.RecordTavernGambling(
                _gambler.id, _city.id, payout, _crowd, _rng);
            // RecordTavernGambling은 순액이 아니라 지급액을 받으므로
            // 위에서 차감한 베팅을 제외한 payout을 넘깁니다.
            string urge = _lossStreak >= 3
                ? " " + L.Get("gambling_urge")
                : _sessionPlays >= 10
                    ? " " + L.Get("gambling_addiction") : "";
            _resultText.text = (net > 0
                ? L.F("gambling_win", _bet, payout, net)
                : net == 0
                    ? L.F("gambling_even", _bet)
                    : L.F("gambling_lose", _bet)) + urge +
                (crowdMsg != null ? "\n" + crowdMsg : "");
            RefreshInfo();
        }

        private int PlaySlot()
        {
            int intel = Intelligence();
            int[] result = new int[3];
            for (int i = 0; i < 3; i++)
                result[i] = _rng.Next(Symbols.Length);
            // 지력이 높을수록 같은 무늬가 겹칠 확률이 오릅니다.
            double pairBoost = Math.Max(0, intel - 50) / 250.0;
            if (_rng.NextDouble() < pairBoost)
                result[1] = result[0];
            if (_rng.NextDouble() < pairBoost / 3.0)
                result[2] = result[0];
            _displayText.text = Symbols[result[0]] + "  " +
                Symbols[result[1]] + "  " + Symbols[result[2]];
            if (result[0] == result[1] && result[1] == result[2])
                return _bet * (8 + intel / 25);
            if (result[0] == result[1] || result[1] == result[2] ||
                result[0] == result[2])
                return _bet * 2;
            return 0;
        }

        private int PlayRoulette()
        {
            int intel = Intelligence();
            int favorable = Math.Max(4, Math.Min(8, 4 + intel / 25));
            int pocket = _rng.Next(12);
            float multiplier;
            if (pocket < favorable)
            {
                float[] table = { 10f, 5f, 3f, 2f, 2f, 1.5f, 1.5f, 1f };
                multiplier = table[Math.Min(pocket, table.Length - 1)];
            }
            else multiplier = pocket < favorable + 2 ? 0.5f : 0f;
            _displayText.text = multiplier > 0f
                ? "×" + multiplier.ToString("0.0") : "×0";
            float scale = 0.8f + intel / 250f;
            return (int)Math.Round(_bet * multiplier * scale);
        }

        private void Borrow()
        {
            if (_gambler == null) return;
            if (_state.BorrowGamblingDebt(_gambler.id, 50))
                _resultText.text = L.F("gambling_borrowed",
                    _state.GamblingDebtOf(_gambler.id));
            else
                _resultText.text = L.Get("gambling_debt_limit");
            RefreshInfo();
        }

        private void Quit()
        {
            string msg = null;
            if (_gambler != null && _sessionPlays > 0)
            {
                msg = L.F("log_tavern_gambling_session",
                    L.Name(_gambler), _sessionPlays, _sessionNet,
                    _state.GamblingDebtOf(_gambler.id));
                _state.AddLog(msg);
            }
            Destroy(gameObject);
            if (_onClose != null) _onClose(msg);
        }

        private void RefreshInfo()
        {
            if (_infoText == null) return;
            _infoText.text = _gambler != null
                ? L.F("gambling_info", L.Name(_gambler),
                    Intelligence(),
                    _state.PersonalGoldOf(_gambler.id),
                    _state.GamblingDebtOf(_gambler.id), _bet,
                    L.Get(_roulette ? "gambling_roulette"
                                    : "gambling_slot"),
                    _crowd, _sessionPlays, _sessionNet)
                : L.Get("life_no_officer");
            if (_borrowButton != null)
                _borrowButton.interactable = _gambler != null &&
                    _state.GamblingDebtOf(_gambler.id) < 200;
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
