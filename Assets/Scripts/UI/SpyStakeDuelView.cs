using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>
    /// 적국 첩자 조우/판돈 대결 화면.
    /// 첩자 임무 차단, 슬롯식 판돈 대결, 패스/이탈, 보물·가족 담보,
    /// 가족 담보 이행 후 석방/몸값/혼인 동맹/정실·측실 혼인관계/
    /// 인질 유지 선택지를
    /// 제공합니다. 가족은 인질/의탁/가문 관계 수치로만 표시합니다.
    /// </summary>
    public class SpyStakeDuelView : MonoBehaviour
    {
        private GameState _state;
        private PendingSpyEncounter _encounter;
        private StakeDuelSession _session;
        private Action<string> _onClose;
        private bool _duelStarted;
        private bool _closed;

        private Text _infoText;
        private Text _displayText;
        private Text _resultText;
        private RectTransform _buttonRoot;
        private CounselAdvice _collateralAdvice; // 담보 처우 자문
        private string _collateralRecKey;

        public static SpyStakeDuelView Show(RectTransform parent,
            GameState state, PendingSpyEncounter encounter,
            Action<string> onClose)
        {
            GameObject go = new GameObject("SpyStakeDuel",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            SpyStakeDuelView view = go.AddComponent<SpyStakeDuelView>();
            view.Build(state, encounter, onClose);
            return view;
        }

        private void Build(GameState state,
            PendingSpyEncounter encounter, Action<string> onClose)
        {
            _state = state;
            _encounter = encounter;
            _onClose = onClose;
            _session = new StakeDuelSession(state, encounter,
                new System.Random());
            if (state != null && encounter != null)
                state.PendingSpyEncounters.Remove(encounter);

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.FitModal(root, 0.9f, CommandKind.Spy);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.08f, 0.09f, 0.13f, 0.98f);

            CityState cs = null;
            if (state != null && encounter != null)
                state.Cities.TryGetValue(encounter.CityId ?? "", out cs);
            Text title = UiFactory.CreateText(root, "Title",
                L.F("stake_title", cs != null ? L.Name(cs.Def) : ""),
                30, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(title.rectTransform, 0, 322, 1100, 40);

            _infoText = UiFactory.CreateText(root, "Info", "", 18,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_infoText.rectTransform, 0, 248, 1160, 104);

            _displayText = UiFactory.CreateText(root, "Display",
                "? ? ?    VS    ? ? ?", 44, UiFactory.Accent,
                TextAnchor.MiddleCenter);
            Place(_displayText.rectTransform, 0, 145, 1000, 70);

            _resultText = UiFactory.CreateText(root, "Result", "", 18,
                UiFactory.TextSub, TextAnchor.MiddleCenter);
            Place(_resultText.rectTransform, 0, 62, 1160, 92);

            _buttonRoot = UiFactory.CreatePanel(root, "Buttons",
                new Color(0f, 0f, 0f, 0f));
            Place(_buttonRoot, 0, -170, 1160, 300);
            // 투명 패널이 클릭을 막지 않게 합니다.
            Image buttonBg = _buttonRoot.GetComponent<Image>();
            if (buttonBg != null) buttonBg.raycastTarget = false;

            UiFactory.CreateBackButton(root, OnBack);
            _resultText.text = L.F("stake_intro",
                state != null ? state.FactionName(encounter.SpyFactionId)
                    : "",
                _session.SpySide.Officer != null
                    ? L.Name(_session.SpySide.Officer) : "");
            Refresh();
        }

        private string SideLine(StakeDuelSide side)
        {
            string pledged = PledgedText(side);
            return L.F("stake_side",
                side.Officer != null ? L.Name(side.Officer) : "",
                _state.FactionName(side.FactionId),
                _session.IntelligenceOf(side),
                _session.BalanceOf(side),
                side.CreditRemaining,
                side.CollateralDebt) +
                "\n" + L.F("stake_pledged", pledged);
        }

        private string PledgedText(StakeDuelSide side)
        {
            var parts = new List<string>();
            foreach (string itemId in side.PledgedItemIds)
            {
                ItemDef item = OfficerLife.ItemById(itemId);
                if (item != null) parts.Add(item.Name);
            }
            foreach (string family in side.FamilyPledges)
                parts.Add(SpyStakeDuel.FamilyKindName(family));
            return parts.Count > 0
                ? string.Join(", ", parts.ToArray())
                : L.Get("stake_none");
        }

        private void Refresh()
        {
            _infoText.text =
                SideLine(_session.PlayerSide) + "\n" +
                SideLine(_session.SpySide) + "\n" +
                L.F("stake_round_info", _session.Round,
                    _session.EffectiveStake,
                    _session.EffectiveStake * 2,
                    _session.TotalPot);
            _displayText.text = _session.LastPlayerSymbols +
                "    VS    " + _session.LastSpySymbols;

            foreach (Transform child in _buttonRoot)
                Destroy(child.gameObject);

            var buttons = new List<Button>();
            if (_session.FamilyDecisionPending &&
                _session.FamilyWinnerFactionId == _state.PlayerFactionId)
            {
                string collateralAbsent;
                CounselAdvice collateralAdvice =
                    AdvisorCounsel.Collateral(_state,
                        _encounter != null ? _encounter.CityId : null,
                        null, out collateralAbsent);
                _resultText.text = JoinResult(
                    L.Get("stake_family_decision_title")) +
                    (collateralAdvice != null
                        ? "\n" + collateralAdvice.RoleLabel + " " +
                          L.Name(collateralAdvice.Advisor) + "의 자문: " +
                          collateralAdvice.Text
                        : !string.IsNullOrEmpty(collateralAbsent)
                            ? "\n" + collateralAbsent : "");
                AdvisorCounsel.Speak(GetComponent<RectTransform>(),
                    collateralAdvice, _state, "collateral_spy");
                string recKey = collateralAdvice != null
                    ? collateralAdvice.RecommendedKey : null;
                if (collateralAdvice != null)
                    collateralAdvice.RecommendedKey = recKey;
                _collateralAdvice = collateralAdvice;
                _collateralRecKey = recKey;
                buttons.Add(MakeButton("FamilyRelease",
                    AdvisorCounsel.Badge(L.Get("stake_family_release"),
                        _collateralAdvice,
                        _collateralRecKey == "release" ? "release" : null),
                    () =>
                        ResolveFamily("release")));
                buttons.Add(MakeButton("FamilyRansom",
                    AdvisorCounsel.Badge(L.F("stake_family_ransom",
                        SpyStakeDuel.FamilyRansomAmount(
                            _session.FamilyKind)), _collateralAdvice,
                        _collateralRecKey == "ransom" ? "ransom" : null),
                    () =>
                        ResolveFamily("ransom")));
                buttons.Add(MakeButton("FamilyMarriage",
                    L.Get("stake_family_marriage"), () =>
                        ResolveFamily("marriage")));
                bool hasPrimary = MarriageSystem.HasPrimary(_state,
                    _session.FamilyWinnerOfficerId);
                buttons.Add(MakeButton("FamilyMarryPrimary",
                    AdvisorCounsel.Badge(L.Get(hasPrimary
                        ? "stake_family_marry_replace"
                        : "stake_family_marry_primary"),
                        _collateralAdvice,
                        _collateralRecKey == "marry_primary"
                            ? "marry_primary" : null), () =>
                        ResolveFamily("marry_primary")));
                buttons.Add(MakeButton("FamilyMarrySecondary",
                    AdvisorCounsel.Badge(
                        L.Get("stake_family_marry_secondary"),
                        _collateralAdvice,
                        _collateralRecKey == "marry_secondary"
                            ? "marry_secondary" : null), () =>
                        ResolveFamily("marry_secondary")));
                buttons.Add(MakeButton("FamilyServant",
                    AdvisorCounsel.Badge(L.Get("stake_family_servant"),
                        _collateralAdvice,
                        _collateralRecKey == "servant"
                            ? "servant" : null), () =>
                        ResolveFamily("servant")));
                buttons.Add(MakeButton("FamilyHold",
                    L.Get("stake_family_hold"), () =>
                        ResolveFamily("hold")));
            }
            else if (_session.Finished)
            {
                buttons.Add(MakeButton("Close", L.Get("stake_close"),
                    Close));
            }
            else if (!_duelStarted)
            {
                buttons.Add(MakeButton("Block", L.Get("stake_block"),
                    () =>
                    {
                        _resultText.text = _session.BlockMission();
                        Refresh();
                    }));
                buttons.Add(MakeButton("Duel", L.Get("stake_duel"),
                    () =>
                    {
                        _duelStarted = true;
                        if (_session.SpyWillLeave)
                            _resultText.text = _session.PlayRound();
                        else
                            _resultText.text = WarningText();
                        Refresh();
                    }));
                buttons.Add(MakeButton("Pass", L.Get("stake_pass"),
                    () =>
                    {
                        _resultText.text = _session.PassEncounter();
                        Refresh();
                    }));
            }
            else
            {
                bool needsCollateral =
                    _session.NeedsCollateral(_session.PlayerSide);
                if (needsCollateral)
                {
                    foreach (ItemDef item in
                             _session.UnpledgedItems(_session.PlayerSide))
                    {
                        ItemDef captured = item;
                        buttons.Add(MakeButton("Pledge_" + captured.Id,
                            L.F("stake_pledge_item", captured.Name,
                                StakeDuelSession.ItemCollateralCredit(
                                    captured)), () =>
                            {
                                _resultText.text = _session.PledgeItem(
                                    _session.PlayerSide, captured.Id);
                                Refresh();
                            }));
                        if (buttons.Count >= 4) break;
                    }
                    string family = _session.NextFamilyPledge(
                        _session.PlayerSide);
                    if (family != null &&
                        _session.UnpledgedItems(
                            _session.PlayerSide).Count == 0)
                    {
                        string capturedFamily = family;
                        buttons.Add(MakeButton("PledgeFamily",
                            L.F("stake_pledge_family",
                                SpyStakeDuel.FamilyKindName(
                                    capturedFamily),
                                StakeDuelSession.FamilyCollateralCredit(
                                    capturedFamily)), () =>
                            {
                                _resultText.text = _session.PledgeFamily(
                                    _session.PlayerSide, capturedFamily);
                                Refresh();
                            }));
                    }
                }
                else
                {
                    buttons.Add(MakeButton("Play",
                        L.F("stake_play", _session.EffectiveStake), () =>
                        {
                            _resultText.text = _session.PlayRound();
                            if (!_session.Finished)
                                _resultText.text = JoinResult(
                                    WarningText());
                            Refresh();
                        }));
                }
                buttons.Add(MakeButton("Leave",
                    L.Get(_session.IsLocked
                        ? "stake_leave_locked" : "stake_leave"), () =>
                    {
                        string msg = _session.Leave(_session.PlayerSide);
                        _resultText.text = _session.Finished
                            ? msg : JoinResult(msg);
                        Refresh();
                    }));
                buttons.Add(MakeButton("Surrender",
                    L.Get("stake_surrender"), () =>
                    {
                        _resultText.text =
                            _session.Surrender(_session.PlayerSide);
                        Refresh();
                    }));
            }
            LayoutButtons(buttons);
        }

        private string WarningText()
        {
            var parts = new List<string>();
            if (_session.PlayerSmartLeaveWarning)
                parts.Add(L.F("stake_player_smart_warning",
                    _session.IntelligenceOf(_session.PlayerSide),
                    L.Name(_session.PlayerSide.Officer)));
            if (_session.SpyWillLeave)
                parts.Add(L.F("stake_spy_smart_warning",
                    _session.IntelligenceOf(_session.SpySide)));
            if (_session.IsLocked)
                parts.Add(L.Get("stake_locked_warning"));
            if (_session.NeedsCollateral(_session.PlayerSide))
                parts.Add(L.Get("stake_need_collateral"));
            return string.Join("\n", parts.ToArray());
        }

        private string JoinResult(string extra)
        {
            string baseText = _session.Finished
                ? _session.ResultText : _session.LastRoundText;
            if (string.IsNullOrEmpty(extra)) return baseText;
            return string.IsNullOrEmpty(baseText)
                ? extra : baseText + "\n" + extra;
        }

        private void ResolveFamily(string choice)
        {
            string msg = _session.ResolveFamilyDecision(choice,
                new System.Random());
            _resultText.text = _session.FamilyDecisionPending
                ? JoinResult(msg)
                : JoinResult(msg);
            Refresh();
            // Refresh가 결과 문구를 덮지 않도록 다시 표시합니다.
            _resultText.text = JoinResult(msg);
        }

        private Button MakeButton(string name, string label, Action action)
        {
            return UiFactory.CreateButton(_buttonRoot, name, label, 18,
                UiFactory.PanelLight, () => action());
        }

        private void LayoutButtons(List<Button> buttons)
        {
            int count = buttons.Count;
            for (int i = 0; i < count; i++)
            {
                int row = i / 2;
                int col = i % 2;
                float x = count == 1 ? 0f : (col == 0 ? -295f : 295f);
                float y = 105f - row * 62f;
                Place(buttons[i].GetComponent<RectTransform>(), x, y,
                    count == 1 ? 560f : 560f, 52f);
            }
        }

        /// <summary>뒤로: 대결 전이면 그냥 보내고(패스) 닫고,
        /// 대결 중이면 자리에서 일어나는 것(Leave)과 같습니다.</summary>
        private void OnBack()
        {
            if (_session == null || _session.Finished) { Close(); return; }
            if (!_duelStarted)
            {
                _session.PassEncounter();
                Close();
                return;
            }
            string msg = _session.Leave(_session.PlayerSide);
            if (_session.Finished) { Close(); return; }
            _resultText.text = JoinResult(msg);
            Refresh();
        }

        private void Close()
        {
            if (_closed) return;
            _closed = true;
            string msg = _session != null ? _session.ResultText : "";
            UiTransitions.PopOutAndDestroy(gameObject);
            if (_onClose != null) _onClose(msg);
        }

        private static void Place(RectTransform rt, float x, float y,
            float width, float height)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(width, height);
        }
    }
}
