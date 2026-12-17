using System;
using System.Collections.Generic;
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
    /// 상대는 일반 손님입니다. 크게 물리면 아내/성인 딸을 담보로
    /// 걸고, 오링나면 정실/측실 혼인관계로 맞이할 수 있어 무명/
    /// 일반 장수도 아내를 구할 수 있습니다. 지력 90 초과 손님은
    /// 판돈이 커지기 전에 떠나고, 플레이어가 크게 지면 가족 담보
    /// 규칙이 반대로 적용됩니다. 일반 여성은 랜덤 얼굴(절차적
    /// 초상화)과 랜덤 능력치를 가지며, 얼굴과 능력치를 보고
    /// 정실/측실/하녀(가사 담당)/놓아주기를 고릅니다.
    /// 성적 묘사는 없습니다.
    /// </summary>
    public partial class TavernGamblingView : MonoBehaviour
    {
        private static readonly string[] Symbols =
            { "용", "호", "봉", "귀", "금", "쌀" };

        private GameState _state;
        private City _city;
        private Officer _gambler;
        private Action<string> _onClose;
        private readonly System.Random _rng = new System.Random();

        private bool _roulette;
        private TavernAccount _house;
        private CityState _town;
        private bool _capital;
        private bool _deedOffer;
        private int _equity;
        private InputField _stakeField;
        private bool _houseInvite;
        private bool _acquired;
        private TavernMachine _machine;
        private TavernInterlude _interlude;
        private int _interludeClosed=-1;

        private bool _machineSeat;
        private Officer _opponent;
        private int _wins, _losses;
        private int matchFloor=10,matchRounds;
        private long playerScore,rivalScore;
        private TavernAccount manager;
        private bool ownerOffer;
        private bool SlotMatch=>(_opponent!=null || manager!=null) && !_roulette;
        private int RivalCash=>manager!=null?(int)Math.Min(manager.Cash,int.MaxValue):_state.PersonalGoldOf(_opponent.id);
        private int MatchedLimit=>Math.Min(_state.PersonalGoldOf(_gambler.id),RivalCash);

        private void MatchStake(int requested)
        {
            matchFloor=Math.Max(matchFloor,requested);
            if(manager!=null && manager.Challenged)manager.ManagerStake=matchFloor;
            _bet=Math.Min(matchFloor,MatchedLimit);
        }

        // Both officers commit the same stake. Reel scores determine who collects the pot.
        private int SettleMatch(long score,int stake)
        {
            playerScore=score;
            int intel=manager!=null?55+10*TavernAccount.Tier(_town):_state.ManualStat(_opponent,"intelligence");
            rivalScore=_roulette?RollWheel(intel,out _):RollSlot(intel,new int[3,3],new int[3]);
            int outcome=playerScore.CompareTo(rivalScore);
            if(outcome>0)_wins++;
            if(outcome<0)_losses++;
            if(manager!=null)manager.Cash+=(1-outcome)*(long)stake;
            else _state.AddPersonalGold(_opponent.id,(1-outcome)*stake);
            return (1+outcome)*stake;
        }

        private void NextMatch(int stake,int net)
        {
            matchRounds++;
            if(manager!=null)manager.ManagerRounds=matchRounds;
            string outcome=net>0?"승리":net<0?"패배":"무승부";
            _resultText.text="배당 점수 "+playerScore+" : "+rivalScore+" · "+outcome+
                "\n각자 "+stake+" · "+(net==0?"서로 판돈 반환":"순손익 "+net.ToString("+0;-0;0"));
            if(MatchedLimit==0){
                _guestBubbleText.text=(RivalCash==0?"내가 다 잃었군.":"다음에 또 겨루세.");
                _resultText.text+=" · 소지금 소진, 대결 종료";
                return;
            }
            if(_roulette){
                _guestBubbleText.text="다음 판도 같은 금액을 걸게요.";
                if(_placed>MatchedLimit)ClearChips();
                _bet=Math.Min(_bet,MatchedLimit);
            }else if(matchRounds%2==0 && matchFloor<MatchedLimit){
                MatchStake((int)Math.Min(MatchedLimit,Math.Min((long)matchFloor*2,int.MaxValue/2)));
                _guestBubbleText.text="이번엔 "+_bet+"까지 올리겠소!";
            }else{
                MatchStake(matchFloor);
                _guestBubbleText.text=_bet==MatchedLimit?"남은 돈을 걸고 승부를 보세!":"다음 판도 "+_bet+"씩 걸어 보세.";
            }
        }
        private string Match => manager!=null?"주모와 대결":_opponent == null ? "혼자 플레이" :
            L.Name(_opponent)+"와 대결   "+_wins+"승 "+_losses+"패";
        private bool CasualSlot => manager==null && _opponent==null && !_roulette && _house==null && !_duelActive &&
            !_duelOfferPending && !_duelPlayerBustPending && !_guestDecisionPending &&
            !_guestPledgeOfferPending && string.IsNullOrEmpty(_guestPledgedKind) &&
            string.IsNullOrEmpty(_playerPledgedKind);

        private void InviteStaff()
        {
            if(_interlude || !CasualSlot || (_decisionCard && _decisionCard.activeSelf))return;
            var staff=OfficerLife.TavernStaffFor(_state,_city.id);
            var account=TavernAccount.Get(_state,_state.Cities[_city.id]);
            var bond=account.Bond(_gambler.id);
            var guest=staff[bond.DancerNext?1:0];
            bond.DancerNext=!bond.DancerNext;
            _interlude=TavernInterlude.Prompt((RectTransform)transform,guest,account,_state,_gambler.id,RefreshInfo,()=>{_interlude=null;_interludeClosed=Time.frameCount;});
        }
        private readonly int[,] _grid = new int[3,3];
        private readonly int[] _rates = new int[3];
        private int _pocket;
        private Text _balanceTitle;
        private int _parity;
        private readonly Button[] _modes = new Button[3];
        private int _bet = 10;
        private int _crowd = 5;
        private int _sessionPlays;
        private int _sessionNet;
        private int _lossStreak;

        private Text _infoText;
        private Text _resultText;
        private Button _borrowButton;
        private Button _playButton;
        private Button[] _decisionButtons;
        // 처우 선택 전용 카드: 도박 컨트롤/심볼을 숨기고 카드만 표시
        private GameObject _decisionCard;
        private RectTransform _decisionCardInner;
        private Text _decisionDesc;
        private Text _womanNameText;
        private readonly System.Collections.Generic.List<GameObject>
            _gamblingControls =
                new System.Collections.Generic.List<GameObject>();

        // 상대 일반 손님 상태
        private string _guestNameKo = "";
        private string _guestNameEn = "";
        private string _guestSurnameKo = "";
        private string _guestSurnameEn = "";
        private int _guestIntel;
        private int _guestPurse;
        private int _guestInitialPurse;
        private string _guestPledgedKind = ""; // wife / daughter
        private int _guestPledgeAtLoss;
        private bool _guestDecisionPending;
        private CounselAdvice _collateralAdvice; // 담보 처우 자문
        // 담보로 걸린 일반 여성의 랜덤 얼굴/능력치(담보 시점에 확정)
        private CommonWomanProfile _guestWomanProfile;
        private GameObject _womanPortrait;
        private Text _womanStatsText;
        // 플레이어 가족 담보 상태
        private bool _playerPledgeOffered;
        private string _playerPledgedKind = "";
        private int _playerPledgeAtNet;
        private bool _playerSmartWarned;
        // 도박판 좌석 표시 (플레이어/상대 초상화·돈·손익)
        private RectTransform _playerSeat;
        private RectTransform _guestSeat;
        private Image _guestSeatFace;
        private Text _playerSeatText;
        private Text _guestSeatText;
        private Text _guestBubbleText;
        private int _lastNet;
        private bool _hasLastNet;
        private int _guestFaceSeed;
        private int _guestWarningStage;
        private bool _guestPledgeOfferPending;
        private string _pendingGuestKind = "";
        private int _playerWarningStage;
        // 대결 구조: 손님이 무조건 대결하지 않고, 플레이어가 돈이
        // 많아 보일 때 확률로 제의합니다. 수락하면 판돈이 단계로
        // 오르며 한쪽이 오링나거나 담보가 정산될 때까지 갑니다.
        private bool _duelActive;
        private bool _duelOfferPending;
        private bool _duelOfferedThisGuest;
        private bool _duelPlayerBustPending;
        private int _duelStage;
        private int _duelStake;
        private int _duelRounds;
        private int _duelNet;
        private readonly System.Collections.Generic.List<Button>
            _betButtons = new System.Collections.Generic.List<Button>();
        // 취기: 평소에는 오링/담보까지 잘 안 가고, 술을 먹어
        // 취했을 때(2단계+)만 대결·담보 단계에 들어갑니다.
        private int _guestDrunk;
        private int _guestAffinity; // 함께 술 마신 호감도(손님당 1회 +10)
        private Button _drinkButton;
        private int PlayerDrunk()
        {
            return _gambler != null
                ? OfficerLife.DrunkLevel(_state, _gambler.id) : 0;
        }
        private int GuestEffectiveIntel()
        {
            return Math.Max(0, _guestIntel - _guestDrunk * 12);
        }

        public static TavernGamblingView Show(RectTransform parent,
            GameState state, City city, Officer gambler,
            Action<string> onClose, bool house = false, bool machineSeat=false, Officer opponent=null,bool challenge=false,bool wheel=false)
        {
            GameObject go = new GameObject("TavernGambling",
                typeof(RectTransform));
            go.transform.SetParent(parent, false);
            TavernGamblingView view =
                go.AddComponent<TavernGamblingView>();
            view._machineSeat=machineSeat; view._opponent=opponent;
            view._town = state.Cities[city.id];
            view._capital = TavernAccount.Capital(state,view._town);
            if (house)
            {
                view._house = TavernAccount.Get(state,view._town);
            }
            var ledger=TavernAccount.Get(state,view._town);
            if(machineSeat && opponent==null && ledger.ManagerRival==gambler.id){
                wheel=ledger.ManagerWheel;
                view.manager=ledger;
                view.matchFloor=ledger.ManagerStake;
                view.matchRounds=ledger.ManagerRounds;
            }
            view.Build(state, city, gambler, onClose);
            if(wheel)view.transform.Find("RouletteTab").GetComponent<Button>().onClick.Invoke();
            if(machineSeat){
                var unused=view.transform.Find(wheel?"SlotTab":"RouletteTab").gameObject;
                unused.SetActive(false);
                view._gamblingControls.Remove(unused);
                var chosen=view.transform.Find(wheel?"RouletteTab":"SlotTab").GetComponent<Button>();
                chosen.interactable=false;
                Place(chosen.GetComponent<RectTransform>(),364,277,502,44);
            }
            if(challenge && view.manager==null){view.OfferOwner();return view;}
            // 이 도시 주점의 주모가 맞이합니다 (도시별 배정)
            var staff = OfficerLife.TavernStaffFor(
                state, city != null ? city.id : null);
            DialogueScroll.Show(parent,
                new System.Collections.Generic.List<DialogueLine>
                {
                    new DialogueLine(
                        staff[0].RoleName + " " + staff[0].Name,
                        ledger.Address(gambler.id,view.manager!=null?"가게를 걸겠습니다. 한쪽의 돈이 다할 때까지 겨뤄요.":machineSeat ? (opponent==null ? "빈자리예요. 편히 즐기세요!" :
                            L.Name(opponent)+" 님과 판돈을 똑같이 걸어요. 두 판마다 상대가 올리고 이긴 쪽이 모두 가져갑니다.") :
                        L.F("life_tavern_hostess_line",
                            city != null ? L.Name(city) : "",
                            staff[0].Name)),
                        staff[0].PortraitId),
                });
            return view;
        }

        private void Build(GameState state, City city, Officer gambler,
            Action<string> onClose)
        {
            _state = state;
            _city = city;
            _gambler = gambler;
            _onClose = onClose;
            if(!_machineSeat)NewGuest();

            RectTransform root = GetComponent<RectTransform>();
            UiFactory.Stretch(root);
            UiFactory.RegisterModal(root);
            Image bg = gameObject.AddComponent<Image>();
            bg.color = new Color(0.11f, 0.07f, 0.10f, 0.98f);

            _balanceTitle = UiFactory.CreateText(root, "Title",
                L.F("gambling_title",
                    _city != null ? L.Name(_city) : ""),
                28, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(_balanceTitle.rectTransform, 364, 325, 504, 38);
            FitText(_balanceTitle);

            _infoText = UiFactory.CreateText(root, "Info", "", 18,
                UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_infoText.rectTransform, 364, 14, 502, 104);
            FitText(_infoText);

            BuildSeats(root);

            var screen = new GameObject("Machine", typeof(RectTransform), typeof(RawImage));
            screen.transform.SetParent(root, false);
            Place((RectTransform)screen.transform, -262, 0, 720, 660);
            _machine = screen.AddComponent<TavernMachine>();
            _machine.Initialize(Play,TavernAccount.Tier(_town));
            _gamblingControls.Add(screen);
            BuildChips(root);

            _resultText = UiFactory.CreateText(root, "Result",
                SlotMatch?"두 판마다 상대가 판돈을 올립니다. 무승부면 돌려받습니다.":L.Get("gambling_hint"), 18, UiFactory.TextSub,
                TextAnchor.MiddleCenter);
            Place(_resultText.rectTransform, 364, -93, 502, 100);
            FitText(_resultText);
            _gamblingControls.Add(_resultText.gameObject);
            _gamblingControls.Add(_infoText.gameObject);

            Button slotTab = UiFactory.CreateButton(root, "SlotTab",
                L.Get("gambling_slot"), 18, UiFactory.PanelLight, () =>
                {
                    if (_machine.Busy) return;
                    ClearChips();
                    _roulette = false;
                    _machine.SetWheel(_roulette);
                    _resultText.text = "가로 한 줄에서 두 개 일치 시 ×2, 세 개 일치 시 ×8 이상";
                    RefreshInfo();
                });
            Place(slotTab.GetComponent<RectTransform>(),
                236, 277, 246, 44);
            _gamblingControls.Add(slotTab.gameObject);
            Button rouletteTab = UiFactory.CreateButton(root,
                "RouletteTab", L.Get("gambling_roulette"), 18,
                UiFactory.PanelLight, () =>
                {
                    if (_machine.Busy) return;
                    if(collateral!=null||matchFinished||manager!=null&&!manager.ManagerWheel)return;
                    if(!_roulette)ClearChips();
                    _roulette = true;
                    if(_bet<=0)_bet=10;
                    _machine.SetWheel(_roulette);
                    _resultText.text = "칩을 선택해 끌거나 칸을 누르세요. 번호 ×12 · 홀짝 ×2";
                    RefreshInfo();
                });
            Place(rouletteTab.GetComponent<RectTransform>(),
                492, 277, 246, 44);
            _gamblingControls.Add(rouletteTab.gameObject);

            string[] modes = { "기본 배당", "홀 ×2", "짝 ×2" };
            for (int i = 0; i < modes.Length; i++)
            {
                int mode = i;
                Button b = UiFactory.CreateButton(root, "Mode" + i, modes[i],
                    17, UiFactory.PanelLight, () =>
                    {
                        if (_machine.Busy) return;
                        ClearChips();
                        _parity = mode;
                        RefreshInfo();
                    });
                Place(b.GetComponent<RectTransform>(), 194 + i * 170, -121, 162, 40);
                _modes[i] = b;
                _gamblingControls.Add(b.gameObject);
            }

            int[] bets = BetTiers();
            for (int i = 0; i < bets.Length; i++)
            {
                int captured = bets[i];
                Button betButton = UiFactory.CreateButton(root,
                    "Bet_" + captured, L.F("gambling_bet", captured),
                    16, UiFactory.PanelLight, () =>
                    {
                        if (_machine.Busy || _duelActive) return;
                        ClearChips();
                        if(SlotMatch){
                            MatchStake(captured);
                            _guestBubbleText.text="좋소. 나도 "+_bet+"을 걸겠소!";
                        }else _bet = captured;
                        if (_stakeField != null) _stakeField.text = _bet.ToString();
                        RefreshInfo();
                    });
                Place(betButton.GetComponent<RectTransform>(),
                    364 + (i - 2f) * 102f, -170, 96, 44);
                _gamblingControls.Add(betButton.gameObject);
                _betButtons.Add(betButton);
            }

            _playButton = UiFactory.CreateButton(root, "Play",
                L.Get("gambling_play"), 21, UiFactory.Accent, Play);
            Place(_playButton.GetComponent<RectTransform>(), 364, -226,
                502, 54);
            _gamblingControls.Add(_playButton.gameObject);
            _borrowButton = UiFactory.CreateButton(root, "Borrow",
                L.Get("gambling_borrow"), 17,
                new Color(0.50f, 0.28f, 0.20f), Borrow);
            Place(_borrowButton.GetComponent<RectTransform>(),
                194, -290, 162, 54);
            _gamblingControls.Add(_borrowButton.gameObject);
            _drinkButton = UiFactory.CreateButton(root, "BuyDrink",
                L.Get("gambling_buy_drink"), 17,
                new Color(0.35f, 0.30f, 0.55f), BuyGuestDrink);
            Place(_drinkButton.GetComponent<RectTransform>(),
                364, -290, 162, 54);
            _gamblingControls.Add(_drinkButton.gameObject);

            Button quit = UiFactory.CreateButton(root, "Quit",
                L.Get("gambling_quit"), 19, UiFactory.PanelLight, Quit);
            Place(quit.GetComponent<RectTransform>(), 534, -290,
                162, 54);
            _gamblingControls.Add(quit.gameObject);

            // 담보 처우 전용 카드: 딤 배경 + 카드(초상화 왼쪽,
            // 능력치/설명 오른쪽, 선택지 2x2 아래). 도박 심볼/버튼과
            // 겹치지 않도록 카드가 뜨면 컨트롤을 숨깁니다.
            RectTransform dim = UiFactory.CreatePanel(root,
                "DecisionDim", new Color(0f, 0f, 0f, 0.78f));
            UiFactory.Stretch(dim);
            _decisionCard = dim.gameObject;
            RectTransform card = UiFactory.CreatePanel(dim,
                "DecisionCard", new Color(0.16f, 0.11f, 0.18f, 1f));
            _decisionCardInner = card;
            Place(card, 0, -15, 1060, 600);
            Text cardTitle = UiFactory.CreateText(card, "CardTitle",
                L.F("gambling_title",
                    _city != null ? L.Name(_city) : ""),
                26, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(cardTitle.rectTransform, 0, 258, 960, 38);
            _decisionDesc = UiFactory.CreateText(card, "CardDesc",
                "", 19, UiFactory.TextMain, TextAnchor.MiddleCenter);
            Place(_decisionDesc.rectTransform, 0, 195, 980, 76);

            // 일반 여성 얼굴/능력치 표시(처우 선택 때만 표시)
            _womanStatsText = UiFactory.CreateText(card, "WomanStats",
                "", 21, UiFactory.TextMain, TextAnchor.MiddleLeft);
            Place(_womanStatsText.rectTransform, 145, 35, 620, 230);
            _womanStatsText.gameObject.SetActive(false);
            // 초상화 아래 이름표 (금테 프레임과 함께 크게 표시)
            _womanNameText = UiFactory.CreateText(card, "WomanName",
                "", 24, UiFactory.Accent, TextAnchor.MiddleCenter);
            Place(_womanNameText.rectTransform, -370, -105, 300, 40);
            _womanNameText.gameObject.SetActive(false);

            _decisionButtons = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                int captured = i;
                _decisionButtons[i] = UiFactory.CreateButton(card,
                    "Decision_" + i, "", 17, UiFactory.Accent,
                    () => OnDecision(captured));
                Place(_decisionButtons[i].GetComponent<RectTransform>(),
                    (i % 2 == 0 ? -255f : 255f),
                    i < 2 ? -140f : -218f, 480, 58);
                _decisionButtons[i].gameObject.SetActive(false);
            }
            _decisionCard.SetActive(false);
            if (_machineSeat || _house != null)
            {
                _drinkButton.gameObject.SetActive(false);
                _gamblingControls.Remove(_drinkButton.gameObject);
            }
            if (_house != null)
            {
                _stakeField = UiFactory.CreateInputField(root,"ExactBet","직접 입력");
                _stakeField.contentType = InputField.ContentType.IntegerNumber;
                _stakeField.characterLimit = 10;
                _stakeField.text = _bet.ToString();
                Place((RectTransform)_stakeField.transform,364,-290,162,54);
                _gamblingControls.Add(_stakeField.gameObject);
                _stakeField.onEndEdit.AddListener(value => {
                    if (!_machine.Busy && int.TryParse(value,out int stake) && stake>0) _bet=stake;
                    RefreshInfo();
                });
            }

            UiFactory.CreateBackButton(root, Quit);
            RefreshInfo();
            OfferDeed();
        }

        private int Intelligence()
        {
            // 취하면 판단력이 떨어져 도박 실수가 늡니다.
            return _gambler != null
                ? Math.Max(0, _state.ManualStat(_gambler, "intelligence")
                    - PlayerDrunk() * 12) : 50;
        }

        private void BuyGuestDrink()
        {
            if (_machine.Busy || _interlude || offerList || matchFinished || ownerOffer) return;
            if (_gambler == null || _guestDecisionPending ||
                _duelOfferPending) return;
            if (!_state.SpendPersonalGold(_gambler.id, 10))
            {
                _resultText.text = L.Get("gambling_no_gold");
                SoundManager.Ensure().PlaySfx("error");
                PopResult();
                return;
            }
            _guestDrunk = Math.Min(3, _guestDrunk + 1);
            SoundManager.Ensure().PlaySfx("coin");
            // 무장과 함께 마시면 호감도 +10. 도박 손님은 가상
            // 인물이라 손님당 한 번만 반영해 반복 구매를 막습니다.
            bool martialBonus = _guestAffinity == 0 &&
                OfficerLife.IsMartialOfficer(_state, _gambler);
            if (martialBonus)
                _guestAffinity +=
                    OfficerLife.MartialDrinkAffinityBonus;
            SpeakGuest(martialBonus
                ? L.Get("gambling_martial_drink_line")
                : L.F("gambling_guest_drink_line", _guestDrunk));
            _resultText.text = L.F("gambling_guest_drunk",
                GuestName(), _guestDrunk, GuestEffectiveIntel()) +
                (_guestAffinity > 0
                    ? " · " + L.F("gambling_martial_drink_affinity",
                        _guestAffinity)
                    : "");
            if (_guestSeat != null)
            {
                _guestSeat.localScale = Vector3.one;
                RealFx.ZoomPulse(_guestSeat, 1.08f, 0.35f);
            }
            PopResult();
            RefreshInfo();
        }

        private void Play()
        {
            if (_machine.Busy || _interlude || offerList || matchFinished || ownerOffer) return;
            if (_gambler == null || _guestDecisionPending ||
                _duelOfferPending || _duelPlayerBustPending) return;
            if (_house != null)
            {
                if (!_house.CanPlay(_gambler.id))
                {
                    _resultText.text = _house.Owned ? "매각된 주점입니다." : "주인 자금 소진 또는 다른 장수와 담보전 중";
                    OfferDeed();
                    return;
                }
                if (!int.TryParse(_stakeField.text,out int bet) || bet<=0 ||
                    (!_capital && bet>CityStakeCap()))
                {
                    _resultText.text = "판돈을 확인하세요. "+(_capital ? "수도는 보유금 내 자유 베팅" : "상한 "+CityStakeCap());
                    return;
                }
                _bet = bet;
            }
            if(_roulette && _placed>0 && !_duelActive)_bet=_placed;
            if (_duelActive) _bet = _duelStake;
            if (_duelActive &&
                _state.PersonalGoldOf(_gambler.id) < _duelStake &&
                string.IsNullOrEmpty(_playerPledgedKind))
            {
                DuelAfterRound(0, false);
                RefreshInfo();
                return;
            }
            if(SlotMatch){
                if(_placed>0 && _bet>MatchedLimit){ClearChips();RefreshInfo();return;}
                MatchStake(_placed>0?_bet:matchFloor);
                if(_bet<=0)return;
            }
            if(manager!=null && (_bet<=0 || _bet>MatchedLimit)){
                _resultText.text="양쪽이 걸 수 있는 최대 금액은 "+MatchedLimit.ToString("N0")+"입니다.";
                return;
            }
            if(_opponent!=null && _state.PersonalGoldOf(_opponent.id)<_bet){
                _resultText.text=L.Name(_opponent)+"의 소지금이 부족합니다. 판돈을 낮춰 주세요.";
                return;
            }
            if (!_state.SpendPersonalGold(_gambler.id, _bet))
            {
                _resultText.text = L.Get("gambling_no_gold");
                SoundManager.Ensure().PlaySfx("error");
                PopResult();
                RefreshInfo();
                return;
            }
            int afterStake=_state.PersonalGoldOf(_gambler.id);
            int stake = _bet;
            // Both sides fund the pot before the first frame of motion.
            if(manager!=null)manager.Cash-=stake;
            else if(_opponent!=null && !_state.SpendPersonalGold(_opponent.id,stake)){
                _state.AddPersonalGold(_gambler.id,stake);
                RefreshInfo();
                return;
            }
            if(manager!=null || _opponent!=null){
                _guestBubbleText.text="각자 "+stake.ToString("N0")+"씩 걸었습니다.";
            }
            long trayUsed=Math.Max(0L,_machine.TrayGold-afterStake);
            _resultText.text=trayUsed==0?"":(L.IsEnglish
                ? $"Stake {stake:N0}   ·   Wallet {stake-trayUsed:N0} + Tray {trayUsed:N0}"
                : $"판돈 {stake:N0}   ·   지갑 {stake-trayUsed:N0} + 기계 {trayUsed:N0}");
            if(trayUsed>0)SoundManager.Ensure().PlaySfx("coin");
            bool casualAtPull=CasualSlot;
            int intel=Intelligence();
            if(_roulette)_pocket=_rng.Next(12);
            else RollSlot(intel,_grid,_rates);
            if(_stakeField)_stakeField.interactable=false;
            int net=0,payout=0;
            string crowdMsg="",urge="";
            _machine.Spin(_grid,_rates,_pocket,stake,0,0,afterStake,
                ()=>FinishRound(net,stake,payout,crowdMsg,urge,casualAtPull),intel,Settle,_state.ManualStat(_gambler,"might"));
            if(_machineSeat)RefreshInfo();

            void Settle(int pocket)
            {
                if(!_roulette && _placed>0){
                    previousBet=stake;
                    ClearChips();
                }
                _pocket=pocket;
                long award=_roulette?WheelAward(intel,pocket):Score(stake,intel,_grid,_rates);
                if(SlotMatch || manager!=null)payout=SettleMatch(award,stake);
                else if (_house != null)
                {
                    int before = _house.DeedLeft;
                    // 개인금 저장 형식의 범위를 넘기지 않는다.
                    award = Math.Min(award,int.MaxValue-_state.PersonalGoldOf(_gambler.id));
                    payout = _house.Settle(_gambler.id,_bet,award);
                    _equity = before-_house.DeedLeft;
                    _acquired = _house.Owned;
                    _stakeField.interactable = false;
                }
                else payout = (int)Math.Min(award,int.MaxValue-afterStake);
                // 취한 상대는 판단 실수로 지급이 늘어납니다.
                if (_house == null && payout > 0 && _guestDrunk > 0 && (!_roulette || _parity == 0 && _placed==0))
                    payout = (int)Math.Round(payout *
                        (1.0 + _guestDrunk * 0.08));
                net = payout - _bet;
                _sessionPlays++;
                _sessionNet += net;
                _lossStreak = net < 0 ? _lossStreak + 1 : 0;
                _crowd = Math.Min(1000000,_crowd + (net > 0 ? 6 + _bet / 10 : 2));
                int debt = _state.GamblingDebtOf(_gambler.id);
                crowdMsg = _state.RecordTavernGambling(
                    _gambler.id, _city.id, payout, _crowd, _rng);
                // RecordTavernGambling은 순액이 아니라 지급액을 받으므로
                // 위에서 차감한 베팅을 제외한 payout을 넘깁니다.
                urge = _lossStreak >= 3
                    ? " " + L.Get("gambling_urge")
                    : _sessionPlays >= 10
                        ? " " + L.Get("gambling_addiction") : "";
                _lastNet = net;
                _hasLastNet = true;
                _machine.Receipt(stake,payout,debt-_state.GamblingDebtOf(_gambler.id));
            }
        }

        private void FinishRound(int net, int stake, int payout, string crowdMsg, string urge,bool casualAtPull)
        {
            if (_house != null)
            {
                _stakeField.interactable = _placed==0;
                _resultText.text = "판돈 "+stake+" · 현금 지급 "+payout+" · 순손익 "+net+
                    (_equity>0 ? " · 담보 차감 "+_equity : "");
                if (_acquired)
                {
                    _resultText.text = L.Name(_city)+" 주점 인수 완료 · 매월 무료 연회 1회";
                    _state.AddLog(_resultText.text);
                }
                SoundManager.Ensure().PlaySfx(net+_equity>0 ? "win" : "clunk");
                _houseInvite = !_house.Bond(_gambler.id).Invited &&
                    (stake>=100 || net>=50 || _sessionNet>=100) &&
                    string.IsNullOrEmpty(_house.Joined);
                RefreshInfo();
                OfferDeed();
                if (!_deedOffer) OfferRest();
                return;
            }
            if (_machineSeat)
            {
                _resultText.text=(_roulette?(_pocket+1)+"번 · ":"")+"판돈 "+stake+" · 지급 "+payout+" · 순손익 "+net;
                if(SlotMatch || manager!=null)NextMatch(stake,net);
                else if(_opponent!=null)
                {
                    int intel=_state.ManualStat(_opponent,"intelligence");
                    long other=RollWheel(intel,out _);
                    _state.AddPersonalGold(_opponent.id,(int)Math.Min(other,int.MaxValue-_state.PersonalGoldOf(_opponent.id)));
                    if(payout>other)_wins++;
                    if(payout<other)_losses++;
                    _resultText.text+="\n"+L.Name(_opponent)+" 지급 "+other+" · 잔액 "+_state.PersonalGoldOf(_opponent.id)+" · "+
                        (payout>other?"승리":payout<other?"패배":"무승부");
                }
                PopResult();
                SoundManager.Ensure().PlaySfx(net>0?"win":net==0?"chime":"lose");
                RefreshInfo();
                if(manager!=null){
                    if(MatchedLimit==0)EndOwnerMatch();
                }else if(SlotMatch && MatchedLimit==0)OnBust();
                else if(_opponent==null){
                    var account=TavernAccount.Get(_state,_town);
                    if(!account.Owned && !account.Pledged && !account.Challenged){
                        var bond=account.Bond(_gambler.id);
                        long before=bond.MachineNet;
                        bond.MachineNet+=net;
                        account.Cash=Math.Max(0L,account.Cash-net);
                        if(before<TavernAccount.Price(_town)/2 && account.Eligible(_town,_gambler.id)){
                            OfferOwner();
                            return;
                        }
                    }
                }
                if(casualAtPull && _machine.Jackpot)InviteStaff();
                return;
            }
            string guestMsg = UpdateGuest(net);
            string duelMsg = DuelAfterRound(net, true);
            if (duelMsg != null)
                guestMsg = guestMsg == null ? duelMsg
                    : guestMsg + "\n" + duelMsg;
            ShowGuestReaction(net);
            _resultText.text = (net > 0
                ? L.F("gambling_win", stake, payout, net)
                : net == 0
                    ? L.F("gambling_even", stake)
                    : L.F("gambling_lose", stake)) +
                " · " + L.F("gambling_round_summary", GuestName(),
                    -net, Math.Max(0, _guestPurse), -GuestLoss(),
                    _sessionNet) + urge +
                (crowdMsg != null ? "\n" + crowdMsg : "") +
                (guestMsg != null ? "\n" + guestMsg : "");
            PopResult();
            SoundManager.Ensure().PlaySfx(net > 0 ? "win" : net == 0 ? "chime" : "lose");
            if (_decisionCard != null && _decisionCard.activeSelf &&
                _decisionDesc != null)
                _decisionDesc.text = _resultText.text;
            RefreshInfo();
            if(casualAtPull && _machine.Jackpot)InviteStaff();
            else MaybeOfferDuel();
        }

        // 플레이어가 상대보다 돈이 많아 보일 때만, 상대가 그 돈을
        // 탐내 확률로 오링 대결을 제의합니다. 무조건 대결이 아닙니다.
        private void MaybeOfferDuel()
        {
            if (_duelActive || _duelOfferPending ||
                _duelOfferedThisGuest || _guestDecisionPending ||
                _guestPledgeOfferPending ||
                !string.IsNullOrEmpty(_guestPledgedKind) ||
                _gambler == null || _sessionPlays < 1) return;
            int gold = _state.PersonalGoldOf(_gambler.id);
            // 평소에는 오링 대결까지 안 갑니다. 취했을 때만 제의.
            if (_guestDrunk < 2) return;
            if (gold < 200 || gold <= _guestPurse * 1.4f) return;
            double ratio = _guestPurse > 0
                ? (double)gold / _guestPurse : 3.0;
            double prob = 0.18 + Math.Min(0.35, (ratio - 1.4) * 0.15)
                + (_guestDrunk - 2) * 0.15
                + (GuestEffectiveIntel() < 60 ? 0.10
                   : GuestEffectiveIntel() > 90 ? -0.15 : 0.0);
            if (_rng.NextDouble() >= prob) return;
            _duelOfferedThisGuest = true;
            _duelOfferPending = true;
            _duelStake = Math.Max(30, Math.Min(CityStakeCap(),
                (int)Math.Round(gold * 0.08 / 10.0) * 10));
            SpeakGuest(L.F("gambling_duel_offer_line", gold,
                _duelStake));
            ShowDecisionButtons(L.Get("gambling_duel_accept"),
                L.Get("gambling_duel_decline"), null, null);
            if (_decisionDesc != null)
                _decisionDesc.text = L.F("gambling_duel_offer",
                    GuestName(), gold, Math.Max(0, _guestPurse),
                    _duelStake, CityStakeCap());
        }

        private string DuelAfterRound(int net, bool countRound)
        {
            if (!_duelActive) return null;
            if (countRound) _duelRounds++;
            _duelNet += net;
            // 플레이어 오링 직전: 담보를 걸거나 포기해야 합니다.
            if (_state.PersonalGoldOf(_gambler.id) < _duelStake &&
                string.IsNullOrEmpty(_playerPledgedKind) &&
                !_guestDecisionPending && !_guestPledgeOfferPending)
            {
                _duelPlayerBustPending = true;
                SpeakGuest(L.Get("gambling_duel_player_bust_line"));
                ShowDecisionButtons(
                    PlayerDrunk() >= 2
                        ? L.Get("gambling_player_pledge") : null,
                    L.Get("gambling_duel_surrender"), null, null);
                if (_decisionDesc != null)
                    _decisionDesc.text = L.F(
                        "gambling_duel_player_bust",
                        _state.PersonalGoldOf(_gambler.id),
                        _duelStake);
                return null;
            }
            // 3판마다 판돈 단계 상승 (도시 상한까지)
            if (_duelRounds % 3 == 0 && _duelStake < CityStakeCap())
            {
                _duelStage++;
                _duelStake = Math.Min(CityStakeCap(), _duelStake * 2);
                _bet = _duelStake;
                SpeakGuest(L.F("gambling_duel_raise_line",
                    _duelStage, _duelStake));
                return L.F("gambling_duel_raise", _duelStage,
                    _duelStake, CityStakeCap());
            }
            return null;
        }

        private void EndDuel()
        {
            _duelActive = false;
            _duelStage = 0;
            _duelRounds = 0;
            _duelNet = 0;
            _bet = BetTiers()[1];
        }

        private static void FitText(Text text)
        {
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 11;
            text.resizeTextMaxSize = 18;
        }

        private void PopResult()
        {
            if (_resultText == null) return;
            _resultText.rectTransform.localScale = Vector3.one;
            RealFx.PopIn(_resultText.rectTransform, 0f, 0.34f);
        }



        private long RollSlot(int intel,int[,] grid,int[] rates)=>Roll(_rng,_bet,intel,grid,rates);

        internal static long Roll(System.Random random,int stake,int intel,int[,] grid,int[] rates)
        {
            double pairBoost = Math.Max(0, intel - 50) / 250.0;
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                    grid[row,col] = random.Next(Symbols.Length);
                if (random.NextDouble() < pairBoost) grid[row,1] = grid[row,0];
                if (random.NextDouble() < pairBoost / 3) grid[row,2] = grid[row,0];
            }
            return Score(stake,intel,grid,rates);
        }

        static long Score(int stake,int intel,int[,] grid,int[] rates)
        {
            int total=0;
            for(int row=0;row<3;row++){
                int a = grid[row,0], b = grid[row,1], c = grid[row,2];
                rates[row] = a == b && b == c ? 8 + intel / 25
                    : a == b || b == c || a == c ? 2 : 0;
                total += rates[row];
            }
            // 세 줄에 같은 비중으로 걸고 마지막에 한 번 반올림한다.
            return (long)Math.Round(stake * (double)total / 3);
        }



        private long RollWheel(int intel,out int result)
        {
            result=_rng.Next(12);
            return WheelAward(intel,result);
        }

        long WheelAward(int intel,int pocket)
        {
            int favorable = Math.Max(4, Math.Min(8, 4 + intel / 25));
            if(_placed>0 && !_duelActive)return ChipPayout(pocket);
            if (_parity != 0)
                return (pocket + 1) % 2 == _parity % 2 ? _bet * 2L : 0;
            float multiplier;
            if (pocket < favorable)
            {
                float[] table = { 10f, 5f, 3f, 2f, 2f, 1.5f, 1.5f, 1f };
                multiplier = table[Math.Min(pocket, table.Length - 1)];
            }
            else multiplier = pocket < favorable + 2 ? 0.5f : 0f;
            float scale = 0.8f + intel / 250f;
            return (long)Math.Round((double)_bet * multiplier * scale);
        }


        private string GuestName()
        {
            return L.IsEnglish ? _guestNameEn : _guestNameKo;
        }

        private void OfferRest()
        {
            if (!_houseInvite) return;
            _houseInvite=false;
            _house.Bond(_gambler.id).Invited=true;
            if(!_machine.Jackpot)TavernHall.Show(transform.parent,_state,_gambler,_house,null,RefreshInfo);
        }

        private void OfferDeed()
        {
            if (_house==null || _house.Owned || _house.Pledged || _house.Cash>0) return;
            _deedOffer=true;
            ShowDecisionButtons("담보전 수락","지금은 그만",null,null);
            _decisionDesc.text = "주인 자금이 바닥났습니다. 가게를 담보로 계속할까요?\n"
                +"가게 가치 "+TavernAccount.Price(_town)+"금화 · 현금 초과 승리분은 담보에서 차감합니다.";
        }

        private int CityStakeCap()
        {
            return TavernAccount.Limit(_town);
        }

        private int[] BetTiers()
        {
            int cap = CityStakeCap();
            if (cap >= 500) return new[] { 10, 50, 100, 300, 500 };
            if (cap >= 300) return new[] { 5, 30, 100, 200, 300 };
            if (cap >= 200) return new[] { 5, 10, 50, 100, 200 };
            if (cap >= 100) return new[] { 5, 10, 30, 50, 100 };
            return new[] { 5, 10, 20, 30, 50 };
        }

        private float StakeScale()
        {
            return Math.Max(0.6f, _guestInitialPurse / 550f);
        }

        private void NewGuest()
        {
            string[,] surnames =
            {
                { "왕", "Wang" }, { "이", "Li" }, { "장", "Zhang" },
                { "유", "Liu" }, { "진", "Chen" }, { "양", "Yang" },
                { "황", "Huang" }, { "주", "Zhou" }, { "오", "Wu" },
                { "서", "Xu" }, { "손", "Sun" }, { "호", "Hu" },
                { "주", "Zhu" }, { "고", "Gao" }, { "임", "Lin" },
                { "하", "He" }, { "곽", "Guo" }, { "마", "Ma" },
                { "나", "Luo" }, { "양", "Liang" },
            };
            string[,] given =
            {
                { "복", "Fu" }, { "재", "Cai" }, { "덕", "De" },
                { "창", "Chang" }, { "흥", "Xing" }, { "만", "Man" },
                { "귀", "Gui" }, { "순", "Shun" }, { "안", "An" },
                { "평", "Ping" }, { "대", "Da" }, { "소", "Xiao" },
            };
            int si = _rng.Next(surnames.GetLength(0));
            int gi = _rng.Next(given.GetLength(0));
            _guestSurnameKo = surnames[si, 0];
            _guestSurnameEn = surnames[si, 1];
            _guestNameKo = _guestSurnameKo + given[gi, 0];
            _guestNameEn = _guestSurnameEn + " " + given[gi, 1];
            // 드물게 지력 90 초과 손님: 판돈 커지기 전에 떠납니다.
            _guestIntel = _rng.Next(100) < 10
                ? 91 + _rng.Next(6) : 35 + _rng.Next(55);
            float cityFactor = 0.55f + CityStakeCap() / 500f;
            _guestInitialPurse = (int)((400 + _rng.Next(301)) *
                cityFactor);
            _duelOfferedThisGuest = false;
            _guestDrunk = _rng.Next(100) < 20 ? 1 : 0;
            _guestAffinity = 0;
            _guestPurse = _guestInitialPurse;
            _guestPledgedKind = "";
            _guestPledgeAtLoss = 0;
            _guestDecisionPending = false;
            _guestWomanProfile = null;
            _guestFaceSeed = _rng.Next(1, 100000);
            _guestWarningStage = 0;
            _guestPledgeOfferPending = false;
            _pendingGuestKind = "";
            HideWomanProfile();
            RefreshGuestSeat(true);
        }

        private void ShowWomanProfile()
        {
            HideWomanProfile();
            if (_guestWomanProfile == null) return;
            // 카드가 활성화된 뒤에 만들어야 팝인/슬라이드 애니메이션이
            // 비활성 오브젝트에서 멈추지 않습니다.
            if (_decisionCard != null)
                _decisionCard.SetActive(true);
            RectTransform card = _decisionCardInner != null
                ? _decisionCardInner
                : GetComponent<RectTransform>();
            CommonWomanPortraitView view =
                CommonWomanPortraitView.Create(card, 260,
                    _guestWomanProfile);
            _womanPortrait = view.gameObject;
            _womanPortrait.SetActive(true);
            RectTransform portraitRt =
                view.GetComponent<RectTransform>();
            Place(portraitRt, -370, 55, 260, 260);
            portraitRt.SetAsLastSibling();
            portraitRt.localScale = Vector3.one;
            RealFx.SlideFrom(portraitRt, new Vector2(-90f, 0f),
                0.50f);
            RealFx.PopIn(portraitRt, 0f, 0.45f);
            if (_womanNameText != null)
            {
                _womanNameText.text =
                    GuestWomanName(_guestPledgedKind) + " (" +
                    SpyStakeDuel.FamilyKindName(_guestPledgedKind) +
                    ")";
                _womanNameText.gameObject.SetActive(true);
                _womanNameText.rectTransform.SetAsLastSibling();
            }
            if (_womanStatsText != null)
            {
                _womanStatsText.text = L.F("common_woman_profile",
                    GuestWomanName(_guestPledgedKind),
                    SpyStakeDuel.FamilyKindName(_guestPledgedKind),
                    _guestWomanProfile.Charm,
                    _guestWomanProfile.Intelligence,
                    _guestWomanProfile.Politics,
                    _guestWomanProfile.Housekeeping);
                _womanStatsText.gameObject.SetActive(true);
                _womanStatsText.rectTransform.localScale =
                    Vector3.one;
                RealFx.PopIn(_womanStatsText.rectTransform,
                    0.12f, 0.38f);
            }
        }

        private void HideWomanProfile()
        {
            if (_womanPortrait != null)
            {
                Destroy(_womanPortrait);
                _womanPortrait = null;
            }
            if (_womanStatsText != null)
                _womanStatsText.gameObject.SetActive(false);
            if (_womanNameText != null)
                _womanNameText.gameObject.SetActive(false);
        }

        private int GuestLoss()
        {
            return _guestInitialPurse - _guestPurse;
        }

        private string GuestWomanNameKo(string kind)
        {
            if (kind == "wife") return _guestSurnameKo + "씨";
            string[] given = { "옥", "란", "향", "주", "련", "영",
                "화", "월", "설", "금" };
            return _guestSurnameKo +
                given[(_guestNameKo.GetHashCode() & int.MaxValue) %
                      given.Length];
        }

        private string GuestWomanNameEn(string kind)
        {
            if (kind == "wife") return "Lady " + _guestSurnameEn;
            string[] given = { "Yu", "Lan", "Xiang", "Zhu", "Lian",
                "Ying", "Hua", "Yue", "Xue", "Jin" };
            return _guestSurnameEn + " " +
                given[(_guestNameEn.GetHashCode() & int.MaxValue) %
                      given.Length];
        }

        private string GuestWomanName(string kind)
        {
            return L.IsEnglish ? GuestWomanNameEn(kind)
                : GuestWomanNameKo(kind);
        }

        /// <summary>
        /// 한 판 결과(net=플레이어 순손익)를 일반 손님에게 반영합니다.
        /// 크게 물린 손님은 아내/성인 딸을 담보로 걸고, 더 잃으면
        /// 오링나 처우 선택이 뜹니다. 플레이어가 크게 지면 가족
        /// 담보 제안이 반대로 뜹니다.
        /// </summary>
        private string UpdateGuest(int net)
        {
            _guestPurse -= net;
            int loss = GuestLoss();

            // 플레이어 가족 담보 이행/해제
            if (!string.IsNullOrEmpty(_playerPledgedKind))
            {
                if (_sessionNet >= _playerPledgeAtNet)
                {
                    _playerPledgedKind = "";
                    return L.Get("gambling_player_pledge_released");
                }
                if (_sessionNet <= _playerPledgeAtNet - 180)
                {
                    string kind = _playerPledgedKind;
                    _playerPledgedKind = "";
                    _state.OfficerFamilyHeldBy[_gambler.id] = "Neutral";
                    _state.OfficerFamilyHostageKind[_gambler.id] = kind;
                    _state.OfficerFamilyHostageSinceTurn[_gambler.id] =
                        _state.TurnCount;
                    _state.OfficerFamilyBond[_gambler.id] =
                        Math.Max(-100, Math.Min(100,
                            SpyStakeDuel.FamilyBondOf(_state,
                                _gambler.id) - 20));
                    _state.AddLoyalty(_gambler.id, -5);
                    string msg = L.F(
                        "gambling_player_pledge_forfeit",
                        SpyStakeDuel.FamilyKindName(kind));
                    _state.AddLog(msg);
                    _state.Alerts.Add(msg);
                    return msg;
                }
            }

            // 지력 90 초과 손님 조기 이탈(판돈 커지기 전)
            if (!_duelActive &&
                string.IsNullOrEmpty(_guestPledgedKind) &&
                !_guestPledgeOfferPending &&
                _guestIntel > 90 && loss >= 120)
            {
                string msg = L.F("gambling_guest_smart_leave",
                    GuestName());
                SpeakGuest(L.Get("gambling_guest_leave_line"));
                LeaveGuestSeat();
                NewGuest();
                return msg;
            }

            // 단계적 경고: 갑자기 담보가 나오지 않게 손실 구간마다
            // 상대 대사로 돈이 떨어져 가는 상황을 알립니다.
            if (string.IsNullOrEmpty(_guestPledgedKind) &&
                !_guestPledgeOfferPending)
            {
                float scale = StakeScale();
                int stage = loss >= 240 * scale ? 3
                    : loss >= 160 * scale ? 2
                    : loss >= 80 * scale ? 1 : 0;
                if (stage > _guestWarningStage)
                {
                    _guestWarningStage = stage;
                    if (stage == 1)
                    {
                        SpeakGuest(L.F(
                            "gambling_guest_warn1_line",
                            Math.Max(0, _guestPurse)));
                        return L.F("gambling_guest_warn1",
                            GuestName(), loss,
                            Math.Max(0, _guestPurse));
                    }
                    if (stage == 2)
                    {
                        SpeakGuest(L.F(
                            "gambling_guest_warn2_line",
                            Math.Max(0, _guestPurse)));
                        return L.F("gambling_guest_warn2",
                            GuestName(), loss,
                            Math.Max(0, _guestPurse));
                    }
                    if (_guestDrunk < 2)
                    {
                        // 맨정신이면 오링/담보까지 안 가고 접습니다.
                        string stopMsg = L.F(
                            "gambling_guest_sober_stop",
                            GuestName(), loss,
                            Math.Max(0, _guestPurse));
                        SpeakGuest(L.Get(
                            "gambling_guest_sober_stop_line"));
                        LeaveGuestSeat();
                        NewGuest();
                        return stopMsg;
                    }
                    // 3단계: 취했을 때만 담보 제안 (수락/거절 선택)
                    _pendingGuestKind = _rng.Next(100) < 55
                        ? "wife" : "daughter";
                    _guestPledgeOfferPending = true;
                    _guestWomanProfile =
                        CommonWomanProfile.Roll(_rng);
                    SpeakGuest(L.F("gambling_guest_pledge_offer_line",
                        SpyStakeDuel.FamilyKindName(
                            _pendingGuestKind)));
                    ShowDecisionButtons(
                        L.Get("gambling_guest_pledge_accept"),
                        L.Get("gambling_guest_pledge_decline"),
                        null, null);
                    return L.F("gambling_guest_pledge_offer",
                        GuestName(), loss,
                        Math.Max(0, _guestPurse),
                        SpyStakeDuel.FamilyKindName(
                            _pendingGuestKind));
                }
            }
            if (!string.IsNullOrEmpty(_guestPledgedKind) &&
                (_guestPurse <= 0 ||
                 loss - _guestPledgeAtLoss >= 160 * StakeScale()))
            {
                _guestDecisionPending = true;
                if (_guestWomanProfile == null)
                    _guestWomanProfile =
                        CommonWomanProfile.Roll(_rng);
                string collateralAbsent;
                _collateralAdvice = AdvisorCounsel.Collateral(
                    _state, _city != null ? _city.id : null,
                    _guestWomanProfile, out collateralAbsent);
                AdvisorCounsel.Speak(GetComponent<RectTransform>(),
                    _collateralAdvice, _state, "collateral_tavern");
                ShowDecisionButtons(
                    L.Get(MarriageSystem.HasPrimary(_state, _gambler.id)
                        ? "stake_family_marry_replace"
                        : "stake_family_marry_primary"),
                    L.Get("stake_family_marry_secondary"),
                    L.Get("gambling_guest_servant_btn"),
                    L.Get("gambling_guest_release_btn"));
                ShowWomanProfile();
                DialogueScroll.Show(
                    GetComponent<RectTransform>(),
                    new System.Collections.Generic.List<DialogueLine>
                    {
                        new DialogueLine(
                            GuestWomanName(_guestPledgedKind),
                            DialogueLines.Pick("collateral", null).Text,
                            _guestWomanProfile),
                    });
                return L.F("gambling_guest_bust", GuestName(),
                    SpyStakeDuel.FamilyKindName(_guestPledgedKind),
                    GuestWomanName(_guestPledgedKind));
            }

            // 플레이어가 크게 지면 반대 상황: 가족 담보 제안
            if (!_duelActive && !_playerPledgeOffered &&
                PlayerDrunk() >= 2 &&
                string.IsNullOrEmpty(_playerPledgedKind) &&
                _sessionNet <= -300 * StakeScale())
            {
                _playerPledgeOffered = true;
                string kind = PlayerNextFamilyKind();
                if (kind != null)
                {
                    ShowDecisionButtons(
                        L.Get("gambling_player_pledge"),
                        L.Get("gambling_player_pledge_decline"),
                        null, null);
                    return L.F("gambling_player_pledge_offer",
                        SpyStakeDuel.FamilyKindName(kind));
                }
            }
            if (_playerWarningStage == 0 && _sessionNet <= -120)
            {
                _playerWarningStage = 1;
                SpeakGuest(L.Get("gambling_guest_taunt1_line"));
            }
            else if (_playerWarningStage == 1 &&
                     _sessionNet <= -220)
            {
                _playerWarningStage = 2;
                SpeakGuest(L.Get("gambling_guest_taunt2_line"));
            }
            if (!_playerSmartWarned && Intelligence() > 90 &&
                _sessionNet <= -120 && _sessionNet > -300)
            {
                _playerSmartWarned = true;
                return L.Get("gambling_player_smart_warning");
            }
            return null;
        }

        private string PlayerNextFamilyKind()
        {
            string held;
            _state.OfficerFamilyHostageKind.TryGetValue(_gambler.id,
                out held);
            if (held != "daughter" && held != "daughter_wife")
                return "daughter";
            if (held != "wife" && held != "daughter_wife")
                return "wife";
            return null;
        }

        private void ShowDecisionButtons(string a, string b,
            string c, string d)
        {
            if (_decisionButtons == null) return;
            if (_decisionCard != null)
                _decisionCard.SetActive(true);
            foreach (GameObject go in _gamblingControls)
                if (go != null) go.SetActive(false);
            if (_decisionDesc != null && _resultText != null)
                _decisionDesc.text = _resultText.text +
                    (_guestDecisionPending && _collateralAdvice != null
                        ? "\n" + _collateralAdvice.RoleLabel + " " +
                          L.Name(_collateralAdvice.Advisor) + "의 자문: " +
                          _collateralAdvice.Text
                        : "");
            string[] labels = { a, b, c, d };
            if (_guestDecisionPending && _collateralAdvice != null)
            {
                string[] keys = { "marry_primary", "marry_secondary",
                                  "servant", "release" };
                for (int i = 0; i < labels.Length; i++)
                    if (!string.IsNullOrEmpty(labels[i]))
                        labels[i] = AdvisorCounsel.Badge(labels[i],
                            _collateralAdvice, keys[i]);
            }
            for (int i = 0; i < _decisionButtons.Length; i++)
            {
                bool show = !string.IsNullOrEmpty(labels[i]);
                _decisionButtons[i].gameObject.SetActive(show);
                if (show)
                {
                    Text label = _decisionButtons[i]
                        .GetComponentInChildren<Text>();
                    if (label != null) label.text = labels[i];
                    RectTransform btnRt = _decisionButtons[i]
                        .GetComponent<RectTransform>();
                    btnRt.localScale = Vector3.one;
                    RealFx.PopIn(btnRt, i * 0.07f, 0.36f);
                }
            }
            if (_playButton != null)
                _playButton.interactable = !_guestDecisionPending;
        }

        private void HideDecisionButtons()
        {
            if (_decisionButtons != null)
                foreach (Button button in _decisionButtons)
                    button.gameObject.SetActive(false);
            if (_decisionCard != null)
                _decisionCard.SetActive(false);
            foreach (GameObject go in _gamblingControls)
                if (go != null) go.SetActive(true);
            foreach (Button mode in _modes) mode.gameObject.SetActive(_roulette);
            if (_playButton != null) _playButton.interactable = true;
        }

        private void OnDecision(int index)
        {
            if (_gambler == null) return;
            if(ownerOffer){
                ownerOffer=false;
                var portrait=_decisionCardInner.Find("Manager");
                if(portrait)Destroy(portrait.gameObject);
                HideDecisionButtons();
                var account=TavernAccount.Get(_state,_town);
                if((index==0||index==1) && _state.PersonalGoldOf(_gambler.id)>0 && account.StartChallenge(_town,_gambler.id,index==1)){
                    gameObject.SetActive(false);
                    Show((RectTransform)transform.parent,_state,_city,_gambler,_onClose,machineSeat:true);
                    Destroy(gameObject);
                }else RefreshInfo();
                return;
            }
            if(offerList){
                CloseOffers();
                matchFinished=true;
                RefreshInfo();
                Quit();
                return;
            }
            if (_deedOffer)
            {
                _deedOffer=false;
                HideDecisionButtons();
                if (index==0) _house.Pledge(_gambler.id,_town);
                RefreshInfo();
                if (index!=0) { Quit(); return; }
                OfferRest();
                return;
            }
            if (_duelOfferPending)
            {
                _duelOfferPending = false;
                HideDecisionButtons();
                if (index == 0)
                {
                    _duelActive = true;
                    _duelStage = 1;
                    _duelRounds = 0;
                    _duelNet = 0;
                    _bet = _duelStake;
                    _resultText.text = L.F("gambling_duel_started",
                        GuestName(), _duelStake, CityStakeCap());
                    SpeakGuest(L.Get("gambling_duel_accept_line"));
                }
                else
                {
                    _resultText.text = L.F(
                        "gambling_duel_declined", GuestName());
                    SpeakGuest(L.Get(
                        "gambling_duel_decline_line"));
                }
                PopResult();
                RefreshInfo();
                return;
            }
            if (_duelPlayerBustPending)
            {
                _duelPlayerBustPending = false;
                HideDecisionButtons();
                if (index == 0)
                {
                    string kind = PlayerNextFamilyKind();
                    if (kind != null)
                    {
                        _playerPledgedKind = kind;
                        _playerPledgeAtNet = _sessionNet;
                        _state.AddPersonalGold(_gambler.id, 300);
                        _resultText.text = L.F(
                            "gambling_player_pledged",
                            SpyStakeDuel.FamilyKindName(kind));
                        SpeakGuest(L.Get(
                            "gambling_duel_pledge_line"));
                    }
                    else
                    {
                        _resultText.text = L.Get(
                            "gambling_duel_no_family");
                        EndDuel();
                        LeaveGuestSeat();
                        NewGuest();
                    }
                }
                else
                {
                    // 대결 포기: 남은 돈으로 위약금을 치르고 종료
                    int fee = Math.Min(_duelStake,
                        _state.PersonalGoldOf(_gambler.id));
                    if (fee > 0)
                        _state.SpendPersonalGold(_gambler.id, fee);
                    _guestPurse += fee;
                    _sessionNet -= fee;
                    _resultText.text = L.F(
                        "gambling_duel_surrendered", GuestName(),
                        fee, _duelNet - fee);
                    SpeakGuest(L.Get(
                        "gambling_duel_surrender_line"));
                    EndDuel();
                    LeaveGuestSeat();
                    NewGuest();
                }
                PopResult();
                RefreshInfo();
                return;
            }
            if (_guestPledgeOfferPending)
            {
                _guestPledgeOfferPending = false;
                HideDecisionButtons();
                if (index == 0)
                {
                    _guestPledgedKind = _pendingGuestKind;
                    _guestPledgeAtLoss = GuestLoss();
                    _resultText.text = L.F(
                        "gambling_guest_pledged", GuestName(),
                        SpyStakeDuel.FamilyKindName(
                            _guestPledgedKind));
                    SpeakGuest(L.Get(
                        "gambling_guest_pledge_accept_line"));
                }
                else
                {
                    string leaving = GuestName();
                    SpeakGuest(L.Get(
                        "gambling_guest_pledge_decline_line"));
                    LeaveGuestSeat();
                    NewGuest();
                    _resultText.text = L.F(
                        "gambling_guest_pledge_declined", leaving,
                        GuestName());
                }
                _pendingGuestKind = "";
                PopResult();
                RefreshInfo();
                return;
            }
            if (_guestDecisionPending)
            {
                if (index == 2 && !OfficerLife.HasRoom(_state,_gambler.id))
                {
                    _decisionDesc.text = "자택 정원이 찼습니다. 다른 선택지를 골라 주세요.";
                    return;
                }
                string kind = _guestPledgedKind;
                string womanKo = GuestWomanNameKo(kind);
                string womanEn = GuestWomanNameEn(kind);
                string guestKo = _guestNameKo;
                string guestEn = _guestNameEn;
                CommonWomanProfile profile = _guestWomanProfile;
                _guestDecisionPending = false;
                HideDecisionButtons();
                HideWomanProfile();
                string msg;
                if (index == 0 || index == 1)
                {
                    string rank = index == 0 ? "primary" : "secondary";
                    string note = MarriageSystem.MarryCommon(_state,
                        _gambler.id, kind, rank, womanKo, womanEn,
                        guestKo, guestEn, profile);
                    _state.AddLoyalty(_gambler.id, 3);
                    msg = L.F("gambling_guest_married",
                        L.Name(_gambler), GuestName(),
                        SpyStakeDuel.FamilyKindName(kind),
                        GuestWomanName(kind),
                        MarriageSystem.RankName(rank)) + note;
                }
                else if (index == 2)
                {
                    string duty = MarriageSystem.TakeCommonAsServant(
                        _state, _gambler.id, kind, womanKo, womanEn,
                        guestKo, guestEn, profile);
                    msg = L.F("gambling_guest_servant",
                        L.Name(_gambler), GuestName(),
                        SpyStakeDuel.FamilyKindName(kind),
                        GuestWomanName(kind), duty);
                }
                else
                {
                    msg = L.F("gambling_guest_released", GuestName(),
                        GuestWomanName(kind));
                }
                msg += index <= 2
                    ? L.F("gambling_guest_grudge_note", guestKo)
                    : L.Get("gambling_guest_no_grudge_note");
                _state.AddLog(msg);
                if (_duelActive)
                {
                    msg += " " + L.F("gambling_duel_ended",
                        _duelNet);
                    EndDuel();
                }
                _resultText.text = msg;
                SoundManager.Ensure().PlaySfx(
                    index <= 1 ? "seal" : index == 2 ? "coin" : "chime");
                PopResult();
                LeaveGuestSeat();
                NewGuest();
                RefreshInfo();
                return;
            }
            // 플레이어 가족 담보 제안 응답
            HideDecisionButtons();
            if (index == 0)
            {
                string kind = PlayerNextFamilyKind();
                if (kind != null)
                {
                    _playerPledgedKind = kind;
                    _playerPledgeAtNet = _sessionNet;
                    _state.AddPersonalGold(_gambler.id, 300);
                    _resultText.text = L.F("gambling_player_pledged",
                        SpyStakeDuel.FamilyKindName(kind));
                    SoundManager.Ensure().PlaySfx("coin");
                    PopResult();
                }
            }
            RefreshInfo();
        }

        private void Borrow()
        {
            if (_machine.Busy || _interlude) return;
            if (_gambler == null) return;
            if (_state.BorrowGamblingDebt(_gambler.id, 50))
            {
                _resultText.text = L.F("gambling_borrowed",
                    _state.GamblingDebtOf(_gambler.id));
                // 빌린 동전이 정보줄로 포물선을 그리며 날아갑니다.
                RectTransform root = GetComponent<RectTransform>();
                Vector2 to = new Vector2(0f, 282f);
                RealFx.ArcFlight(root, MinigameFx.CoinSprite(),
                    Color.white, new Vector2(220f, -115f), to,
                    38f, 140f, 0.55f, () =>
                    {
                        MinigameFx.Burst(root, to,
                            new Color(1f, 0.88f, 0.4f), 16, 220f);
                        SoundManager.Ensure().PlaySfx("coin");
                    }, 540f);
            }
            else
            {
                _resultText.text = L.Get("gambling_debt_limit");
                SoundManager.Ensure().PlaySfx("error");
                if (_borrowButton != null)
                {
                    RectTransform borrowRt = _borrowButton
                        .GetComponent<RectTransform>();
                    borrowRt.anchoredPosition =
                        new Vector2(220f, -115f);
                    RealFx.Shake(borrowRt, 7f, 0.32f);
                }
            }
            PopResult();
            RefreshInfo();
        }

        private void Quit()
        {
            if (_machine.Busy || _interlude || _interludeClosed==Time.frameCount) return;
            if(ownerOffer){OnDecision(2);return;}
            if(offerList){OnDecision(3);return;}
            if(collateral!=null && !Redeem())return;
            if (_deedOffer) { OnDecision(1); return; }
            if (_duelOfferPending)
            {
                OnDecision(1);
                return;
            }
            if (_duelActive)
            {
                // 대결 중단 조건: 담보가 걸렸으면 정산 전 중단 불가.
                // 아니면 현재 판돈을 위약금으로 내야 떠날 수 있습니다.
                if (!string.IsNullOrEmpty(_guestPledgedKind) ||
                    !string.IsNullOrEmpty(_playerPledgedKind) ||
                    _guestPledgeOfferPending ||
                    _guestDecisionPending)
                {
                    _resultText.text = L.Get(
                        "gambling_duel_stop_locked");
                    SpeakGuest(L.Get(
                        "gambling_duel_stop_locked_line"));
                    PopResult();
                    return;
                }
                int fee = _duelStake;
                if (_state.PersonalGoldOf(_gambler.id) < fee)
                {
                    _resultText.text = L.F(
                        "gambling_duel_stop_no_gold", fee);
                    SpeakGuest(L.Get(
                        "gambling_duel_stop_locked_line"));
                    PopResult();
                    return;
                }
                _state.SpendPersonalGold(_gambler.id, fee);
                _guestPurse += fee;
                _sessionNet -= fee;
                _resultText.text = L.F("gambling_duel_stopped",
                    GuestName(), fee, _duelNet - fee);
                SpeakGuest(L.Get("gambling_duel_stop_line"));
                EndDuel();
                LeaveGuestSeat();
                NewGuest();
                PopResult();
                RefreshInfo();
                return;
            }
            string msg = null;
            if (_gambler != null && _sessionPlays > 0)
            {
                msg = L.F("log_tavern_gambling_session",
                    L.Name(_gambler), _sessionPlays, _sessionNet,
                    _state.GamblingDebtOf(_gambler.id));
                _state.AddLog(msg);
            }
            UiTransitions.PopOutAndDestroy(gameObject);
            if (_onClose != null) _onClose(msg);
        }

        private void RefreshInfo()
        {
            if (_infoText == null) return;
            int totalGold=_gambler==null?0:_state.PersonalGoldOf(_gambler.id);
            _balanceTitle.text=L.F("gambling_title",_city!=null?L.Name(_city):"")+"   ·   소지금 "+totalGold.ToString("N0");
            if(SlotMatch && _placed==0 && !_machine.Busy)MatchStake(matchFloor);
            _machine.SyncBalance(totalGold);
            long wallet=totalGold-_machine.TrayGold;
            string split=L.IsEnglish?$"Wallet {wallet:N0} · Tray {_machine.TrayGold:N0}":
                $"지갑 {wallet:N0} · 기계 {_machine.TrayGold:N0}";
            // Show the affordable stake before the next pull. Never change a duel contract.
            if(!_roulette && !_duelActive && _gambler!=null && !_machine.Busy){
                int coins=_state.PersonalGoldOf(_gambler.id);
                if(coins>0 && coins<_bet){
                    _bet=coins;
                    if(_stakeField!=null)_stakeField.SetTextWithoutNotify(coins.ToString());
                }
            }
            for (int i = 0; i < _modes.Length; i++)
            {
                _modes[i].gameObject.SetActive(_roulette &&
                    (_decisionCard == null || !_decisionCard.activeSelf));
                _modes[i].interactable = _placed>0 || _parity != i;
                _modes[i].GetComponentInChildren<Text>(true).color =
                    _placed==0 && _parity == i ? UiFactory.Accent : UiFactory.TextMain;
            }
            Place(_resultText.rectTransform, 364, _roulette ? -71 : -93, 500, _roulette ? 56 : 100);
            _infoText.text = _gambler != null
                ? L.F("gambling_info", L.Name(_gambler),
                    Intelligence(),
                    _state.PersonalGoldOf(_gambler.id),
                    _state.GamblingDebtOf(_gambler.id), _bet,
                    L.Get(_roulette ? "gambling_roulette"
                                    : "gambling_slot"),
                    _crowd, _sessionPlays, _sessionNet) +
                    "\n" + L.F("gambling_guest_info", GuestName(),
                        GuestEffectiveIntel(),
                        Math.Max(0, _guestPurse)) +
                    (PlayerDrunk() > 0
                        ? " · " + L.F("gambling_player_drunk_badge",
                            PlayerDrunk()) : "") +
                    (!string.IsNullOrEmpty(_guestPledgedKind)
                        ? " · " + SpyStakeDuel.FamilyKindName(
                            _guestPledgedKind)
                        : "") +
                    "\n" + L.F("gambling_stake_cap", CityStakeCap()) +
                    (_duelActive
                        ? " · " + L.F("gambling_duel_info",
                            _duelStage, _duelStake, _duelRounds,
                            (_duelNet >= 0 ? "+" : "") + _duelNet)
                        : "")
                : L.Get("life_no_officer");
            if (_house != null)
            {
                string title = _house.Owned ? "매각 완료" : "주인 보유 "+_house.Cash.ToString("N0")+"금화";
                _infoText.text = title+" · "+(_capital ? "수도 · 상한 없음" : "판돈 상한 "+CityStakeCap())
                    +" · 선택 "+_bet+"금화\n"+split
                    +" · 빚 "+_state.GamblingDebtOf(_gambler.id)
                    +" · "+(_house.Pledged ? "남은 담보 "+_house.DeedLeft+" / "+_house.DeedPrice :
                    "현금 순이익은 주인 잔액 한도");
                _stakeField.interactable=_placed==0 && !_machine.Busy;
                if (_house.Owned) _playButton.interactable=false;
            }
            else if(_machineSeat)
                _infoText.text=Match+" · 판돈 "+_bet+" · 소지금 "+_state.PersonalGoldOf(_gambler.id)+
                    " · 빚 "+_state.GamblingDebtOf(_gambler.id)+"\n"+split+" · 누적 "+_sessionNet;
            else if(_gambler!=null && _machine.TrayGold>0)_infoText.text+="\n"+split;
            if (_borrowButton != null)
                _borrowButton.interactable = _gambler != null &&
                    _state.GamblingDebtOf(_gambler.id) < 200;
            foreach (Button b in _betButtons)
                if (b != null) b.interactable = !_duelActive;
            if (_drinkButton != null)
                _drinkButton.interactable = _guestDrunk < 3;
            RefreshSeats();
            RefreshChips(totalGold);
            if(_opponent!=null || manager!=null){
                _borrowButton.gameObject.SetActive(false);
                transform.Find("RouletteTab").GetComponent<Button>().interactable=!_machineSeat&&manager==null&&collateral==null&&!matchFinished;
                _playButton.interactable=MatchedLimit>0&&!matchFinished;
                if(collateral!=null)_infoText.text+="\n담보 "+collateral.name+" · 상환액 "+collateral.advance;
                if(SlotMatch){
                    var tiers=BetTiers();
                    for(int i=0;i<_betButtons.Count;i++)
                        _betButtons[i].interactable=tiers[i]>_bet && _bet<MatchedLimit && (i==0||tiers[i-1]<MatchedLimit);
                    _playButton.GetComponentInChildren<Text>().text=matchFinished||_bet==0?"대결 종료":(_bet==MatchedLimit?"올인 · ":"동일 판돈 · ")+_bet+"씩 걸기";
                }else _playButton.GetComponentInChildren<Text>().text=L.Get("gambling_play");
            }
        }

        private string GuestPortraitId()
        {
            int idx = ((_guestFaceSeed % 120) + 120) % 120 + 1;
            return "male_" + idx.ToString("00");
        }

        private void BuildSeats(RectTransform root)
        {
            _playerSeat = UiFactory.CreatePanel(root, "PlayerSeat",
                new Color(0.20f, 0.16f, 0.28f, 0.95f));
            Place(_playerSeat, 195, 160, 170, 210);
            _playerSeat.localScale = Vector3.one * .84f;
            _playerSeat.GetComponent<Image>().raycastTarget = false;
            if (_gambler != null)
            {
                OfficerPortraitView portrait =
                    OfficerPortraits.Create(_playerSeat, _gambler, 118f);
                Place(portrait.GetComponent<RectTransform>(),
                    0, 38, 118, 118);
            }
            _playerSeatText = UiFactory.CreateText(_playerSeat,
                "PlayerSeatText", "", 15, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            Place(_playerSeatText.rectTransform, 0, -62, 166, 78);
            _playerSeatText.raycastTarget = false;
            _gamblingControls.Add(_playerSeat.gameObject);

            if(_machineSeat && _opponent==null && manager==null)return;
            _guestSeat = UiFactory.CreatePanel(root, "GuestSeat",
                new Color(0.28f, 0.18f, 0.16f, 0.95f));
            Place(_guestSeat, 533, 160, 170, 186);
            _guestSeat.GetComponent<Image>().raycastTarget = false;
            RectTransform faceRt = UiFactory.CreatePanel(_guestSeat,
                "GuestFace", Color.white);
            Place(faceRt, 0, 38, 118, 118);
            _guestSeatFace = faceRt.GetComponent<Image>();
            _guestSeatFace.preserveAspect = true;
            _guestSeatFace.raycastTarget = false;
            _guestSeatText = UiFactory.CreateText(_guestSeat,
                "GuestSeatText", "", 15, UiFactory.TextMain,
                TextAnchor.MiddleCenter);
            Place(_guestSeatText.rectTransform, 0, -62, 166, 78);
            _guestSeatText.raycastTarget = false;
            _gamblingControls.Add(_guestSeat.gameObject);

            // 상대 말풍선 (매판 반응)
            RectTransform bubble = UiFactory.CreatePanel(root,
                "GuestBubble", new Color(0.96f, 0.92f, 0.80f, 0.97f));
            Place(bubble, 364, 160, 168, 112);
            bubble.GetComponent<Image>().raycastTarget = false;
            _guestBubbleText = UiFactory.CreateText(bubble,
                "GuestBubbleText",
                L.Get("gambling_guest_sit_line"), 16,
                new Color(0.20f, 0.14f, 0.08f),
                TextAnchor.MiddleCenter);
            Place(_guestBubbleText.rectTransform, 0, 0, 156, 100);
            _guestBubbleText.raycastTarget = false;
            _gamblingControls.Add(bubble.gameObject);
            if(manager!=null){
                var host=OfficerLife.TavernStaffFor(_state,_city.id)[0];
                _guestSeatFace.sprite=ArtLoader.LoadSprite("Commercial/VirtualPortraits/"+host.PortraitId);
                _guestBubbleText.text="제가 이기면 가게를 지키는 겁니다.";
            }else if(_machineSeat){
                _guestSeatFace.enabled=false;
                Place(OfficerPortraits.Create(_guestSeat,_opponent,118f).GetComponent<RectTransform>(),0,30,118,118);
                _guestBubbleText.text="같은 판돈을 걸고 이긴 쪽이 다 갖는 거요!";
            }else RefreshGuestSeat(true);
        }

        private void RefreshGuestSeat(bool slideIn)
        {
            if (_guestSeatFace != null)
            {
                Sprite sprite = ArtLoader.LoadSprite(
                    "Commercial/VirtualPortraits/" +
                    GuestPortraitId());
                if (sprite != null)
                {
                    _guestSeatFace.sprite = sprite;
                    _guestSeatFace.color = Color.white;
                }
                else
                {
                    _guestSeatFace.sprite =
                        UiFactory.CircleSprite();
                    _guestSeatFace.color =
                        new Color(0.55f, 0.48f, 0.42f);
                }
            }
            if (slideIn && _guestSeat != null)
            {
                _guestSeat.anchoredPosition =
                    new Vector2(533f, 160f);
                _guestSeat.localScale = Vector3.one;
                RealFx.SlideFrom(_guestSeat,
                    new Vector2(190f, 0f), 0.45f);
                RealFx.PopIn(_guestSeat, 0f, 0.40f);
            }
            RefreshSeats();
        }

        private void LeaveGuestSeat()
        {
            if (_guestSeat == null) return;
            RectTransform seat = _guestSeat;
            Vector2 from = seat.anchoredPosition;
            RealFx.Tween(seat, 0.55f, 0f, k =>
            {
                if (seat == null) return false;
                seat.anchoredPosition = from +
                    new Vector2(230f * RealFx.EaseInOut(k), 0f);
                seat.localScale = Vector3.one *
                    Mathf.Lerp(1f, 0.72f, k);
                return true;
            }, () =>
            {
                // 새 손님이 앉을 자리로 복귀 (빈 자리 연출 후 교체)
                if (seat != null)
                {
                    seat.anchoredPosition =
                        new Vector2(533f, 160f);
                    seat.localScale = Vector3.one;
                }
            });
            if (_guestBubbleText != null)
                _guestBubbleText.text =
                    L.Get("gambling_guest_empty_seat");
        }

        private void RefreshSeats()
        {
            if (_playerSeatText != null && _gambler != null)
            {
                _playerSeatText.text = L.F(
                    "gambling_player_seat", L.Name(_gambler),
                    Intelligence(),
                    _state.PersonalGoldOf(_gambler.id),
                    _hasLastNet
                        ? (_lastNet >= 0 ? "+" : "") + _lastNet
                        : "-",
                    (_sessionNet >= 0 ? "+" : "") + _sessionNet);
            }
            if(_machineSeat){
                if(manager!=null)_guestSeatText.text="주모 · "+RivalCash.ToString("N0")+"\n"+
                    (!_machine.Busy && !matchFinished && _bet>0 && _bet<=RivalCash?"베팅 후 "+(RivalCash-_bet).ToString("N0"):_losses+"승 "+_wins+"패");
                else if(_guestSeatText)_guestSeatText.text=L.Name(_opponent)+" · "+_state.PersonalGoldOf(_opponent.id)+"\n"+_losses+"승 "+_wins+"패";
                return;
            }
            if (_house != null && _guestSeatText != null)
            {
                _guestSeatText.text = "주점 주인\n"+_house.Cash.ToString("N0")+"금화";
                _guestBubbleText.text = _house.Owned ? "가게 매각 완료" :
                    _house.Pledged ? "가게를 걸겠습니다." : "지급 한도를 확인해 주세요.";
                return;
            }
            if (_guestSeatText != null)
            {
                int guestNet = -GuestLoss();
                _guestSeatText.text = L.F(
                    "gambling_guest_seat", GuestName(),
                    GuestEffectiveIntel(),
                    Math.Max(0, _guestPurse),
                    _hasLastNet
                        ? (-_lastNet >= 0 ? "+" : "") + (-_lastNet)
                        : "-",
                    (guestNet >= 0 ? "+" : "") + guestNet) +
                    (!string.IsNullOrEmpty(_guestPledgedKind)
                        ? "\n★" + SpyStakeDuel.FamilyKindName(
                            _guestPledgedKind)
                        : _guestWarningStage > 0
                            ? "\n" + L.F(
                                "gambling_guest_warning_stage",
                                _guestWarningStage)
                            : "") +
                    (_guestDrunk > 0
                        ? "\n" + L.F("gambling_drunk_badge",
                            _guestDrunk) : "");
            }
        }

        private void SpeakGuest(string text)
        {
            if (_guestBubbleText != null)
                _guestBubbleText.text = text;
            DialogueScroll.Show(GetComponent<RectTransform>(),
                new System.Collections.Generic.List<DialogueLine>
                {
                    new DialogueLine(GuestName(), text,
                        GuestPortraitId()),
                });
        }

        private void ShowGuestReaction(int net)
        {
            if (_guestBubbleText == null) return;
            string line;
            if (_guestDrunk >= 2)
                line = L.F(net > 0
                    ? "gambling_guest_drunk_lose_line"
                    : net < 0 ? "gambling_guest_drunk_win_line"
                    : "gambling_guest_drunk_even_line",
                    Math.Abs(net));
            else if (net > 0)
                line = _sessionNet > 0 && _sessionPlays % 3 == 0
                    ? L.Get("gambling_guest_raise_line")
                    : L.F("gambling_guest_lose_line", net);
            else if (net < 0)
                line = L.F("gambling_guest_win_line", -net);
            else line = L.Get("gambling_guest_even_line");
            _guestBubbleText.text = line;
            RectTransform bubbleRt =
                _guestBubbleText.rectTransform.parent
                    as RectTransform;
            if (bubbleRt != null)
            {
                bubbleRt.localScale = Vector3.one;
                RealFx.PopIn(bubbleRt, 0f, 0.30f);
            }
            if (_guestSeat != null)
            {
                _guestSeat.localScale = Vector3.one;
                if (net > 0) RealFx.Shake(_guestSeat, 5f, 0.30f);
                else if (net < 0)
                    RealFx.ZoomPulse(_guestSeat, 1.07f, 0.30f);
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

        void OfferOwner()
        {
            var account=TavernAccount.Get(_state,_town);
            if(!account.Eligible(_town,_gambler.id))return;
            ownerOffer=true;
            ShowDecisionButtons("슬롯 대결","룰렛 대결","나중에",null);
            var host=OfficerLife.TavernStaffFor(_state,_city.id)[0];
            _decisionDesc.text="주모 "+host.Name+" · 이대로는 손실이 너무 큽니다. 가게를 걸고 한 판 겨뤄요.\n"+
                "주모 소지금 "+(TavernAccount.Price(_town)/2).ToString("N0")+" · 주모의 돈이 바닥나면 이 주점을 인수합니다.";
            var face=UiFactory.CreatePanel(_decisionCardInner,"Manager",Color.white);
            Place(face,0,18,200,200);
            face.GetComponent<Image>().sprite=ArtLoader.LoadSprite("Commercial/VirtualPortraits/"+host.PortraitId);
        }

        void EndOwnerMatch()
        {
            if(!manager.FinishChallenge(_gambler.id,_state.PersonalGoldOf(_gambler.id)))return;
            matchFinished=true;
            bool won=manager.Owner==_gambler.id;
            string line=won?"주인님, 제가 졌습니다. 앞으로 이곳은 제가 지점장으로 맡아 잘 꾸려 가겠습니다.":
                "이번에는 제가 가게를 지켰군요. 다음에 또 들러 주세요.";
            _resultText.text=L.Name(_city)+(won?" 주점 인수 완료 · 이달 연회 1회 무료":" 주점 대결 패배");
            _guestBubbleText.text=won?"잘 부탁드립니다, 주인님!":"가게를 지켰어요!";
            _state.AddLog(_resultText.text);
            RefreshInfo();
            var host=OfficerLife.TavernStaffFor(_state,_city.id)[0];
            DialogueScroll.Show((RectTransform)transform,new List<DialogueLine>{
                new DialogueLine((won?"지점장 ":"주모 ")+host.Name,line,host.PortraitId)});
        }
    }
}
