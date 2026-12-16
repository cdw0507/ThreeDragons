using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 내정 수행 중 드물게 발생하는 적국 첩자 장수 조우 대기열 항목.
    /// UI가 도시 패널을 다시 열 때 소비합니다.
    /// </summary>
    public class PendingSpyEncounter
    {
        public string CityId;
        public string ExecutorOfficerId;
        public string SpyOfficerId;
        public string SpyFactionId;
        public string Command;
        public int Turn;
    }

    /// <summary>판돈 대결 한쪽의 담보/신용 상태.</summary>
    public class StakeDuelSide
    {
        public Officer Officer;
        public string FactionId;
        public bool IsPlayerSide;
        public int CreditRemaining;
        public int CollateralDebt;
        public List<string> PledgedItemIds = new List<string>();
        public List<string> FamilyPledges = new List<string>();
        public bool MissedLeaveWindow;

        public string OfficerId
        {
            get { return Officer != null ? Officer.id : ""; }
        }
    }

    /// <summary>
    /// 적국 첩자 조우와 판돈 대결.
    ///
    /// 규칙 요약:
    /// - 치안 등 내정 수행 중 드물게 적국 첩자 장수와 조우합니다.
    /// - 첩자 임무를 막거나, 슬롯식 판돈 대결로 승부하거나, 패스할 수 있습니다.
    /// - 양측 개인돈을 걸고 라운드가 진행되며 판돈은 점점 커집니다.
    /// - 지력 90 초과 장수는 판돈이 커지기 전 잔액이 작으면 기본적으로
    ///   판을 떠나 손실을 끊습니다(AI 상대에게 자동 적용, 플레이어에게는
    ///   경고로 표시하고 계속하면 떠날 타이밍을 놓친 것으로 봅니다).
    /// - 판돈이 커진 뒤에는 떠나는 데 위약금/담보 정산 조건이 붙습니다.
    /// - 개인돈이 부족하면 보유 명품(보물)을 담보로 걸고, 그래도
    ///   부족하면 가족(딸/아내) 담보 단계까지 진행합니다.
    /// - 오링나면 진 쪽 장수는 포로가 되고, 담보 명품은 승자에게
    ///   이전되며, 가족 담보는 인질/의탁/가문 관계 수치로만 처리합니다.
    ///   가족에 대한 후속 선택지는 석방/몸값/혼인 동맹/인질 유지 같은
    ///   비성적 외교·가문 처리만 둡니다.
    /// </summary>
    public class StakeDuelSession
    {
        private static readonly int[] StakeSteps =
            { 30, 50, 80, 120, 180, 260, 380, 550, 800, 1100 };
        private static readonly string[] Symbols =
            { "용", "호", "봉", "귀", "금", "쌀" };

        public GameState State;
        public PendingSpyEncounter Encounter;
        public StakeDuelSide PlayerSide;
        public StakeDuelSide SpySide;
        public int Round = 1;
        public int TotalPot;
        public bool Finished;
        public string ResultText = "";
        public string LastRoundText = "";
        public string LastPlayerSymbols = "? ? ?";
        public string LastSpySymbols = "? ? ?";

        // 가족 담보 이행 후 비성적 후속 처리 대기 상태
        public bool FamilyDecisionPending;
        public string FamilyOfficerId = "";
        public string FamilyOriginFactionId = "";
        public string FamilyWinnerFactionId = "";
        public string FamilyWinnerOfficerId = "";
        public string FamilyKind = "";

        private readonly Random _rng;

        public StakeDuelSession(GameState state,
            PendingSpyEncounter encounter, Random rng)
        {
            State = state;
            Encounter = encounter;
            _rng = rng ?? new Random();
            Officer playerOfficer = null;
            Officer spyOfficer = null;
            if (state != null && state.Data != null && encounter != null)
            {
                state.Data.OfficerById.TryGetValue(
                    encounter.ExecutorOfficerId ?? "", out playerOfficer);
                state.Data.OfficerById.TryGetValue(
                    encounter.SpyOfficerId ?? "", out spyOfficer);
            }
            PlayerSide = new StakeDuelSide
            {
                Officer = playerOfficer,
                FactionId = state != null ? state.PlayerFactionId : "",
                IsPlayerSide = true,
            };
            SpySide = new StakeDuelSide
            {
                Officer = spyOfficer,
                FactionId = encounter != null ? encounter.SpyFactionId : "",
                IsPlayerSide = false,
            };
            if (playerOfficer == null || spyOfficer == null)
            {
                Finished = true;
                ResultText = L.Get("stake_cannot");
            }
        }

        public int NextStake
        {
            get
            {
                int idx = Math.Max(0, Math.Min(StakeSteps.Length - 1,
                    Round - 1));
                return StakeSteps[idx];
            }
        }

        /// <summary>판돈이 커져 자유롭게 떠나기 어려워진 상태.</summary>
        public bool IsLocked
        {
            get
            {
                return TotalPot >= 300 || NextStake >= 120 ||
                       PlayerSide.PledgedItemIds.Count > 0 ||
                       SpySide.PledgedItemIds.Count > 0 ||
                       PlayerSide.FamilyPledges.Count > 0 ||
                       SpySide.FamilyPledges.Count > 0 ||
                       PlayerSide.MissedLeaveWindow ||
                       SpySide.MissedLeaveWindow;
            }
        }

        public int BalanceOf(StakeDuelSide side)
        {
            return side == null ? 0 : State.PersonalGoldOf(side.OfficerId);
        }

        public int AvailableOf(StakeDuelSide side)
        {
            return side == null ? 0
                : BalanceOf(side) + Math.Max(0, side.CreditRemaining);
        }

        public int IntelligenceOf(StakeDuelSide side)
        {
            return side == null || side.Officer == null
                ? 50 : State.EffectiveIntelligence(side.Officer);
        }

        public StakeDuelSide OpponentOf(StakeDuelSide side)
        {
            return side == PlayerSide ? SpySide : PlayerSide;
        }

        public List<ItemDef> UnpledgedItems(StakeDuelSide side)
        {
            var result = new List<ItemDef>();
            if (side == null) return result;
            foreach (ItemDef item in OfficerLife.ItemsOf(State,
                         side.OfficerId))
                if (!side.PledgedItemIds.Contains(item.Id))
                    result.Add(item);
            result.Sort((a, b) =>
            {
                int kind = KindOrder(a.Kind).CompareTo(KindOrder(b.Kind));
                return kind != 0 ? kind : a.Price.CompareTo(b.Price);
            });
            return result;
        }

        private static int KindOrder(string kind)
        {
            // 보물부터 담보로 걸고, 무기/명마는 뒤로 미룹니다.
            if (kind == "treasure") return 0;
            if (kind == "weapon") return 1;
            return 2;
        }

        /// <summary>
        /// 다음 가족 담보 단계. 이미 인질/의탁 상태인 가족은 다시
        /// 걸 수 없습니다. 반환값: "daughter" / "wife" / null.
        /// </summary>
        public string NextFamilyPledge(StakeDuelSide side)
        {
            if (side == null) return null;
            string heldKind;
            State.OfficerFamilyHostageKind.TryGetValue(side.OfficerId,
                out heldKind);
            bool daughterUsed = side.FamilyPledges.Contains("daughter") ||
                heldKind == "daughter" || heldKind == "daughter_wife";
            bool wifeUsed = side.FamilyPledges.Contains("wife") ||
                heldKind == "wife" || heldKind == "daughter_wife";
            if (!daughterUsed) return "daughter";
            if (!wifeUsed) return "wife";
            return null;
        }

        public bool HasCollateralOption(StakeDuelSide side)
        {
            return UnpledgedItems(side).Count > 0 ||
                   NextFamilyPledge(side) != null;
        }

        /// <summary>
        /// 다음 판돈을 감당하려면 담보를 걸어야 하는 상태인지 여부.
        /// 상대도 감당 못 하고 담보가 없으면 올인 판돈으로 낮춰지므로
        /// 담보를 강제하지 않습니다.
        /// </summary>
        public bool NeedsCollateral(StakeDuelSide side)
        {
            if (Finished || side == null) return false;
            if (AvailableOf(side) >= NextStake) return false;
            if (!HasCollateralOption(side)) return false;
            StakeDuelSide other = OpponentOf(side);
            return AvailableOf(other) >= NextStake ||
                   HasCollateralOption(other);
        }

        /// <summary>실제로 걸리는 판돈(담보 없는 쪽은 올인으로 축소).</summary>
        public int EffectiveStake
        {
            get
            {
                int raw = NextStake;
                int p = AvailableOf(PlayerSide);
                int s = AvailableOf(SpySide);
                if (p <= 0 || s <= 0) return 0;
                bool pCan = p >= raw || HasCollateralOption(PlayerSide);
                bool sCan = s >= raw || HasCollateralOption(SpySide);
                if (pCan && sCan) return raw;
                return Math.Min(raw, Math.Min(p, s));
            }
        }

        public static int ItemCollateralCredit(ItemDef item)
        {
            return item == null ? 0 : Math.Max(200, item.Price / 2);
        }

        public static int FamilyCollateralCredit(string kind)
        {
            return kind == "wife" ? 400 : 300;
        }

        public string PledgeItem(StakeDuelSide side, string itemId)
        {
            if (Finished || side == null) return ResultText;
            ItemDef item = OfficerLife.ItemById(itemId);
            if (item == null || side.PledgedItemIds.Contains(itemId) ||
                !OfficerLife.Owns(State, side.OfficerId, itemId))
                return LastRoundText;
            side.PledgedItemIds.Add(itemId);
            side.CreditRemaining += ItemCollateralCredit(item);
            LastRoundText = L.F("stake_pledged_item",
                L.Name(side.Officer), item.Name,
                ItemCollateralCredit(item));
            return LastRoundText;
        }

        public string PledgeFamily(StakeDuelSide side, string kind)
        {
            if (Finished || side == null) return ResultText;
            if (NextFamilyPledge(side) != kind) return LastRoundText;
            side.FamilyPledges.Add(kind);
            side.CreditRemaining += FamilyCollateralCredit(kind);
            LastRoundText = L.F("stake_pledged_family",
                L.Name(side.Officer),
                SpyStakeDuel.FamilyKindName(kind),
                FamilyCollateralCredit(kind));
            return LastRoundText;
        }

        private void AutoPledge(StakeDuelSide side)
        {
            int guard = 0;
            while (AvailableOf(side) < NextStake && guard++ < 8)
            {
                List<ItemDef> items = UnpledgedItems(side);
                if (items.Count > 0)
                {
                    PledgeItem(side, items[0].Id);
                    continue;
                }
                string family = NextFamilyPledge(side);
                if (family != null)
                {
                    PledgeFamily(side, family);
                    continue;
                }
                break;
            }
        }

        /// <summary>
        /// 지력 90 초과 장수의 조기 이탈 조건: 판돈이 커지기 전이고
        /// 잔액이 작을 때 기본적으로 판을 떠납니다.
        /// </summary>
        public bool SmartLeaveCondition(StakeDuelSide side)
        {
            if (Finished || side == null || IsLocked) return false;
            if (IntelligenceOf(side) <= 90) return false;
            int balance = BalanceOf(side);
            return TotalPot < 300 &&
                   (balance <= 120 || balance <= NextStake * 2);
        }

        public bool SpyWillLeave
        {
            get { return SmartLeaveCondition(SpySide); }
        }

        public bool PlayerSmartLeaveWarning
        {
            get { return SmartLeaveCondition(PlayerSide); }
        }

        /// <summary>첩자 임무를 막는 선택지.</summary>
        public string BlockMission()
        {
            if (Finished) return ResultText;
            CityState cs;
            int security = Encounter != null &&
                State.Cities.TryGetValue(Encounter.CityId ?? "", out cs)
                ? cs.Security : 50;
            int chance = 45 +
                (IntelligenceOf(PlayerSide) -
                 IntelligenceOf(SpySide)) / 2 +
                security / 5 +
                State.EffectiveMight(PlayerSide.Officer) / 10;
            chance = Math.Max(15, Math.Min(90, chance));
            Finished = true;
            if (_rng.Next(100) < chance)
            {
                State.AddMerit(PlayerSide.OfficerId, 15);
                State.AddExp(PlayerSide.OfficerId, "intelligence", 10);
                State.GrantIntel(PlayerSide.FactionId, SpySide.FactionId,
                    Encounter.CityId, 1);
                int captureChance = 45 +
                    (State.EffectiveMight(PlayerSide.Officer) -
                     State.EffectiveMight(SpySide.Officer)) / 2;
                captureChance = Math.Max(10, Math.Min(85, captureChance));
                if (_rng.Next(100) < captureChance)
                {
                    ResultText = L.F("stake_block_success_capture",
                        L.Name(PlayerSide.Officer), L.Name(SpySide.Officer),
                        State.FactionName(SpySide.FactionId));
                    State.AddLog(ResultText);
                    State.CaptureOfficerForStakeDuel(SpySide.OfficerId,
                        SpySide.FactionId, PlayerSide.FactionId, _rng);
                }
                else
                {
                    ResultText = L.F("stake_block_success_escape",
                        L.Name(PlayerSide.Officer), L.Name(SpySide.Officer));
                    State.AddLog(ResultText);
                }
                State.AddRelation(PlayerSide.FactionId, SpySide.FactionId,
                    -5);
            }
            else
            {
                int level = IntelligenceOf(SpySide) >= 85 ? 2 : 1;
                State.GrantIntel(SpySide.FactionId, PlayerSide.FactionId,
                    Encounter.CityId, level);
                State.AddRelation(PlayerSide.FactionId, SpySide.FactionId,
                    -10);
                ResultText = L.F("stake_block_fail",
                    L.Name(SpySide.Officer),
                    State.FactionName(SpySide.FactionId), level);
                State.AddLog(ResultText);
                State.Alerts.Add(ResultText);
            }
            return ResultText;
        }

        /// <summary>대결 시작 전 패스(놓아주기).</summary>
        public string PassEncounter()
        {
            if (Finished) return ResultText;
            Finished = true;
            // 패스는 과한 불이익 없이 첩자를 놓아줍니다. 다만 낮은
            // 확률로 기본 정보가 새어 나갈 수 있습니다.
            if (_rng.Next(100) < 30)
                State.GrantIntel(SpySide.FactionId, PlayerSide.FactionId,
                    Encounter.CityId, 1);
            ResultText = L.F("stake_pass_result",
                L.Name(SpySide.Officer));
            State.AddLog(ResultText);
            return ResultText;
        }

        private void PayStake(StakeDuelSide side, int stake)
        {
            int cash = Math.Min(BalanceOf(side), stake);
            if (cash > 0) State.SpendPersonalGold(side.OfficerId, cash);
            int credit = stake - cash;
            if (credit > 0)
            {
                side.CreditRemaining =
                    Math.Max(0, side.CreditRemaining - credit);
                side.CollateralDebt += credit;
            }
        }

        private void ReceiveWinnings(StakeDuelSide side, int amount,
            int netStake)
        {
            int remaining = amount;
            int repayCollateral = Math.Min(side.CollateralDebt, remaining);
            side.CollateralDebt -= repayCollateral;
            remaining -= repayCollateral;
            // 주점 도박 빚은 순이익 범위에서 먼저 상환합니다.
            int repayGambling = Math.Min(State.GamblingDebtOf(side.OfficerId),
                Math.Min(remaining, Math.Max(0, netStake)));
            if (repayGambling > 0)
            {
                State.OfficerGamblingDebt[side.OfficerId] =
                    State.GamblingDebtOf(side.OfficerId) - repayGambling;
                remaining -= repayGambling;
            }
            if (remaining > 0)
                State.AddPersonalGold(side.OfficerId, remaining);
        }

        private int RollSlot(StakeDuelSide side, out string display)
        {
            int intel = IntelligenceOf(side);
            int[] result = new int[3];
            for (int i = 0; i < 3; i++)
                result[i] = _rng.Next(Symbols.Length);
            double pairBoost = Math.Max(0, intel - 50) / 250.0;
            if (_rng.NextDouble() < pairBoost)
                result[1] = result[0];
            if (_rng.NextDouble() < pairBoost / 3.0)
                result[2] = result[0];
            display = Symbols[result[0]] + " " + Symbols[result[1]] +
                      " " + Symbols[result[2]];
            int score;
            if (result[0] == result[1] && result[1] == result[2])
                score = 100 + result[0];
            else if (result[0] == result[1] || result[1] == result[2] ||
                     result[0] == result[2])
                score = 50 + Math.Max(result[0],
                    Math.Max(result[1], result[2]));
            else
                score = Math.Max(result[0],
                    Math.Max(result[1], result[2]));
            // 지력 보정과 미세 난수로 동점을 줄입니다.
            return score * 10 + intel / 5 + _rng.Next(10);
        }

        private void RecordDuelPlay(StakeDuelSide side)
        {
            int plays = State.GamblingPlaysOf(side.OfficerId) + 1;
            State.OfficerGamblingPlays[side.OfficerId] = plays;
            if (plays % 5 == 0)
                EconomyUnits.SpendStamina(State, side.Officer, 6, _rng);
            if (plays % 10 == 0)
                State.AddExp(side.OfficerId, "intelligence", 2);
        }

        /// <summary>슬롯식 판돈 대결 한 라운드 진행.</summary>
        public string PlayRound()
        {
            if (Finished) return ResultText;
            if (SpyWillLeave)
                return FinishSpySmartLeave();
            if (PlayerSmartLeaveWarning)
            {
                // 지력 90 초과인데도 계속하면 떠날 타이밍을 놓친 것으로
                // 보고 이후 이탈 조건이 붙습니다.
                PlayerSide.MissedLeaveWindow = true;
            }
            AutoPledge(SpySide);
            if (NeedsCollateral(PlayerSide))
            {
                LastRoundText = L.Get("stake_need_collateral");
                return LastRoundText;
            }
            if (AvailableOf(PlayerSide) <= 0)
                return FinishBust(PlayerSide, SpySide);
            if (AvailableOf(SpySide) <= 0)
                return FinishBust(SpySide, PlayerSide);

            int stake = EffectiveStake;
            if (stake <= 0)
            {
                return AvailableOf(PlayerSide) <= AvailableOf(SpySide)
                    ? FinishBust(PlayerSide, SpySide)
                    : FinishBust(SpySide, PlayerSide);
            }
            PayStake(PlayerSide, stake);
            PayStake(SpySide, stake);
            int pot = stake * 2;
            TotalPot += pot;

            string playerDisplay;
            string spyDisplay;
            int playerScore = RollSlot(PlayerSide, out playerDisplay);
            int spyScore = RollSlot(SpySide, out spyDisplay);
            LastPlayerSymbols = playerDisplay;
            LastSpySymbols = spyDisplay;
            RecordDuelPlay(PlayerSide);
            RecordDuelPlay(SpySide);

            StakeDuelSide winner = playerScore >= spyScore
                ? PlayerSide : SpySide;
            StakeDuelSide loser = OpponentOf(winner);
            ReceiveWinnings(winner, pot, stake);
            LastRoundText = winner == PlayerSide
                ? L.F("stake_round_win", Round, stake, pot,
                      L.Name(SpySide.Officer))
                : L.F("stake_round_lose", Round, stake, pot,
                      L.Name(SpySide.Officer));
            State.AddLog(LastRoundText);
            Round++;

            if (AvailableOf(loser) <= 0 && !HasCollateralOption(loser))
                return FinishBust(loser, winner);
            return LastRoundText;
        }

        private string FinishSpySmartLeave()
        {
            Finished = true;
            State.AddMerit(PlayerSide.OfficerId, 10);
            State.AddRelation(PlayerSide.FactionId, SpySide.FactionId, -5);
            ResultText = L.F("stake_spy_smart_leave",
                L.Name(SpySide.Officer), IntelligenceOf(SpySide),
                BalanceOf(SpySide));
            State.AddLog(ResultText);
            return ResultText;
        }

        /// <summary>
        /// 판을 떠납니다. 판돈이 커지기 전에는 자유롭게, 커진 뒤에는
        /// 위약금을 내고 담보 채무를 정산해야 합니다. 정산하지 못하면
        /// 담보 명품/가족 담보가 이행됩니다.
        /// </summary>
        public string Leave(StakeDuelSide side)
        {
            if (Finished || side == null) return ResultText;
            StakeDuelSide other = OpponentOf(side);
            if (!IsLocked && side.CollateralDebt <= 0)
            {
                Finished = true;
                if (side == SpySide)
                {
                    State.AddMerit(PlayerSide.OfficerId, 10);
                    ResultText = L.F("stake_spy_leave_result",
                        L.Name(SpySide.Officer));
                }
                else
                {
                    State.GrantIntel(SpySide.FactionId,
                        PlayerSide.FactionId, Encounter.CityId, 1);
                    ResultText = L.F("stake_leave_result",
                        L.Name(PlayerSide.Officer),
                        L.Name(SpySide.Officer));
                }
                State.AddLog(ResultText);
                return ResultText;
            }

            int exitFee = Math.Max(120, NextStake);
            if (AvailableOf(side) < exitFee && side.CollateralDebt > 0 &&
                BalanceOf(side) <= 0)
            {
                LastRoundText = L.F("stake_leave_denied", exitFee);
                return LastRoundText;
            }
            int fee = Math.Min(exitFee, AvailableOf(side));
            if (fee > 0)
            {
                PayStake(side, fee);
                ReceiveWinnings(other, fee, fee);
            }
            // 담보 채무 정산: 현금으로 갚지 못하면 담보가 이행됩니다.
            string confiscated = SettleCollateralDebt(side, other, true);
            Finished = true;
            if (side == SpySide)
            {
                State.AddMerit(PlayerSide.OfficerId, 15);
                ResultText = L.F("stake_spy_leave_locked",
                    L.Name(SpySide.Officer), fee) + confiscated;
            }
            else
            {
                State.GrantIntel(SpySide.FactionId, PlayerSide.FactionId,
                    Encounter.CityId, TotalPot >= 600 ? 2 : 1);
                ResultText = L.F("stake_leave_locked_result",
                    L.Name(PlayerSide.Officer), fee) + confiscated;
            }
            State.AddLog(ResultText);
            if (FamilyDecisionPending && !other.IsPlayerSide)
                ResolveFamilyDecision(AiFamilyChoice(), _rng);
            return ResultText;
        }

        public string Surrender(StakeDuelSide side)
        {
            if (Finished || side == null) return ResultText;
            return FinishBust(side, OpponentOf(side));
        }

        /// <summary>
        /// 담보 채무를 현금으로 정산합니다. 부족하면 담보 명품을
        /// 승자에게 이전하고 가족 담보는 인질/의탁 상태로 이행합니다.
        /// 반환값은 결과 문장에 붙일 설명입니다.
        /// </summary>
        private string SettleCollateralDebt(StakeDuelSide loser,
            StakeDuelSide winner, bool allowConfiscation)
        {
            if (loser.CollateralDebt > 0)
            {
                int pay = Math.Min(BalanceOf(loser),
                    loser.CollateralDebt);
                if (pay > 0)
                {
                    State.SpendPersonalGold(loser.OfficerId, pay);
                    ReceiveWinnings(winner, pay, pay);
                    loser.CollateralDebt -= pay;
                }
            }
            if (!allowConfiscation || loser.CollateralDebt <= 0)
                return "";
            string text = "";
            foreach (string itemId in new List<string>(
                         loser.PledgedItemIds))
            {
                ItemDef item = OfficerLife.ItemById(itemId);
                if (OfficerLife.TransferItem(State, loser.OfficerId,
                        winner.OfficerId, itemId) && item != null)
                {
                    // 명품 담보를 빼앗긴 것도 가치에 비례해 원한 누적
                    // (가격 500이면 +10, 1200이면 +24, 개당 최대 30)
                    State.AddPairGrudge(loser.OfficerId,
                        winner.OfficerId,
                        Math.Max(3, Math.Min(30, item.Price / 50)));
                    // 명품 담보를 강탈한 승자는 신뢰도가 떨어집니다.
                    State.AddTrust(winner.OfficerId, -2);
                    text += "\n" + L.F("stake_item_confiscated",
                        item.Name, L.Name(winner.Officer));
                }
            }
            loser.PledgedItemIds.Clear();
            if (loser.FamilyPledges.Count > 0)
            {
                string kind = loser.FamilyPledges.Contains("daughter") &&
                              loser.FamilyPledges.Contains("wife")
                    ? "daughter_wife" : loser.FamilyPledges[0];
                // 이미 다른 가족이 인질/의탁 상태면 종류를 합칩니다.
                string existing;
                if (State.OfficerFamilyHostageKind.TryGetValue(
                        loser.OfficerId, out existing) &&
                    !string.IsNullOrEmpty(existing) && existing != kind)
                    kind = "daughter_wife";
                State.OfficerFamilyHeldBy[loser.OfficerId] =
                    winner.FactionId;
                State.OfficerFamilyHostageKind[loser.OfficerId] = kind;
                State.OfficerFamilyHostageSinceTurn[loser.OfficerId] =
                    State.TurnCount;
                State.OfficerFamilyBond[loser.OfficerId] =
                    Math.Max(-100, Math.Min(100,
                        SpyStakeDuel.FamilyBondOf(State, loser.OfficerId) -
                        20));
                // 가족 담보를 빼앗긴 쪽은 승자를 향해 원한이 깊어집니다.
                // 아내/첩/딸 누구든 빼앗긴 인원수만큼(1명당 30)
                // 누적되어, 두 명을 잃으면 악연(60+)이 됩니다.
                // 딸만 걸어 한 명을 잃으면 그만큼만 쌓입니다.
                int takenCount = kind == "daughter_wife" ? 2 : 1;
                int grudgeDelta = takenCount * 30;
                // 가족 담보를 빼앗은 승자는 신뢰도가 크게 떨어집니다.
                State.AddTrust(winner.OfficerId, -4 * takenCount);
                State.AddPairGrudge(loser.OfficerId, winner.OfficerId,
                    grudgeDelta);
                FamilyDecisionPending = true;
                FamilyOfficerId = loser.OfficerId;
                FamilyOriginFactionId = loser.FactionId;
                FamilyWinnerFactionId = winner.FactionId;
                FamilyWinnerOfficerId = winner.OfficerId;
                FamilyKind = kind;
                text += "\n" + L.F("stake_family_hostage",
                    L.Name(loser.Officer),
                    SpyStakeDuel.FamilyKindName(kind),
                    State.FactionName(winner.FactionId));
            }
            loser.FamilyPledges.Clear();
            loser.CollateralDebt = 0;
            loser.CreditRemaining = 0;
            return text;
        }

        private string FinishBust(StakeDuelSide loser,
            StakeDuelSide winner)
        {
            if (Finished) return ResultText;
            Finished = true;
            // 승자 담보 채무는 딴 판돈으로 정산된 것으로 보고 해제합니다.
            winner.CollateralDebt = 0;
            winner.CreditRemaining = 0;
            winner.PledgedItemIds.Clear();
            winner.FamilyPledges.Clear();

            string confiscated = "";
            if (loser.PledgedItemIds.Count > 0 ||
                loser.FamilyPledges.Count > 0)
            {
                // 오링 상태에서는 남은 담보 채무와 무관하게 담보가
                // 이행됩니다.
                if (loser.CollateralDebt <= 0)
                    loser.CollateralDebt = 1;
                confiscated = SettleCollateralDebt(loser, winner, true);
            }
            State.AddMerit(winner.OfficerId, 30);
            State.AddExp(winner.OfficerId, "intelligence", 20);
            State.AddLoyalty(winner.OfficerId, 2);
            State.AddRelation(winner.FactionId, loser.FactionId, -15);
            ResultText = L.F("stake_bust_result",
                L.Name(loser.Officer), L.Name(winner.Officer),
                State.FactionName(winner.FactionId)) + confiscated;
            State.AddLog(ResultText);
            State.Alerts.Add(ResultText);
            // 진 쪽 장수는 승자 세력의 포로가 됩니다. 군주면 후계가
            // 세워지며, 플레이어가 져도 같은 규칙입니다.
            State.CaptureOfficerForStakeDuel(loser.OfficerId,
                loser.FactionId, winner.FactionId, _rng);
            if (FamilyDecisionPending && !winner.IsPlayerSide)
            {
                string decision = ResolveFamilyDecision(
                    AiFamilyChoice(), _rng);
                if (!string.IsNullOrEmpty(decision))
                    ResultText += "\n" + decision;
            }
            return ResultText;
        }

        private string AiFamilyChoice()
        {
            int relation = State.GetRelation(FamilyWinnerFactionId,
                FamilyOriginFactionId);
            FactionState origin;
            bool originAlive = State.Factions.TryGetValue(
                FamilyOriginFactionId ?? "", out origin) && origin.Alive;
            int roll = _rng.Next(100);
            // 신뢰도 낮은 승자는 담보를 모두 차지하는 선택을
            // 훨씬 자주 합니다(여포급 77%, 둘 다 걸렸으면 85%).
            // 명품 담보는 이미 전부 몰수된 상태입니다.
            int keepChance = State.CollateralKeepAllChance(
                FamilyWinnerOfficerId, FamilyKind);
            if (roll < keepChance)
            {
                int sub = _rng.Next(100);
                if (MarriageSystem.HasPrimary(State,
                        FamilyWinnerOfficerId))
                    return sub < 60 ? "marry_secondary" : "servant";
                if (sub < 45) return "marry_primary";
                return sub < 80 ? "marry_secondary" : "servant";
            }
            int rest = roll - keepChance;
            int restTotal = Math.Max(1, 100 - keepChance);
            if (originAlive && relation > -20 &&
                rest < restTotal * 25 / 100)
                return "marriage";
            if (originAlive && origin.Gold >=
                SpyStakeDuel.FamilyRansomAmount(FamilyKind) &&
                rest < restTotal * 65 / 100)
                return "ransom";
            if (rest < restTotal * 90 / 100) return "release";
            return "hold";
        }

        /// <summary>
        /// 가족 담보 이행 후 비성적 후속 처리:
        /// release(석방) / ransom(몸값) / marriage(혼인 동맹) /
        /// marry_primary·marry_secondary(부인/성인 딸을 정실/측실
        /// 혼인관계로 맞이하기) / hold(인질·의탁 유지). 가족은
        /// 인질/의탁/가문 관계·혼인관계 수치로만 표현됩니다.
        /// </summary>
        public string ResolveFamilyDecision(string choice, Random rng)
        {
            if (!FamilyDecisionPending) return "";
            if (rng == null) rng = _rng;
            Officer officer = null;
            State.Data.OfficerById.TryGetValue(FamilyOfficerId ?? "",
                out officer);
            string officerName = officer != null ? L.Name(officer) : "";
            string kindName = SpyStakeDuel.FamilyKindName(FamilyKind);
            string winnerName = State.FactionName(FamilyWinnerFactionId);
            string originName = State.FactionName(FamilyOriginFactionId);
            string msg;

            if (choice == "ransom")
            {
                int amount = SpyStakeDuel.FamilyRansomAmount(FamilyKind);
                FactionState origin;
                FactionState winner;
                if (!State.Factions.TryGetValue(
                        FamilyOriginFactionId ?? "", out origin) ||
                    !origin.Alive || origin.Gold < amount)
                {
                    return L.F("stake_family_ransom_no_gold",
                        originName, amount);
                }
                origin.Gold -= amount;
                if (State.Factions.TryGetValue(
                        FamilyWinnerFactionId ?? "", out winner))
                    winner.Gold += amount;
                ClearFamilyHostage(5);
                State.AddPairGrudge(FamilyOfficerId,
                    FamilyWinnerOfficerId, -10);
                State.AddRelation(FamilyWinnerFactionId,
                    FamilyOriginFactionId, 5);
                msg = L.F("stake_family_ransom_paid", originName,
                    amount, officerName, kindName);
            }
            else if (choice == "marriage")
            {
                FactionState origin;
                FactionState winner;
                bool canMarry = State.Factions.TryGetValue(
                        FamilyOriginFactionId ?? "", out origin) &&
                    origin.Alive &&
                    State.Factions.TryGetValue(
                        FamilyWinnerFactionId ?? "", out winner) &&
                    winner.Alive &&
                    FamilyOriginFactionId != FamilyWinnerFactionId;
                if (!canMarry)
                {
                    ClearFamilyHostage(15);
                    State.AddRelation(FamilyWinnerFactionId,
                        FamilyOriginFactionId, 15);
                    msg = L.F("stake_family_released", winnerName,
                        officerName, kindName);
                }
                else
                {
                    string pair = GameState.PairKey(
                        FamilyWinnerFactionId, FamilyOriginFactionId);
                    State.RegisterAlliance(FamilyWinnerFactionId,
                        FamilyOriginFactionId, true);
                    int until;
                    State.NonAggressionUntilTurn.TryGetValue(pair,
                        out until);
                    State.NonAggressionUntilTurn[pair] =
                        Math.Max(until, State.TurnCount + 12);
                    State.WarUntilTurn.Remove(pair);
                    ClearFamilyHostage(40);
                    State.AddPairGrudge(FamilyOfficerId,
                        FamilyWinnerOfficerId, -30);
                    State.AddRelation(FamilyWinnerFactionId,
                        FamilyOriginFactionId, 35);
                    msg = L.F("stake_family_marriage_done", winnerName,
                        originName, officerName);
                }
            }
            else if (choice == "marry_primary" ||
                     choice == "marry_secondary")
            {
                // 부인/성인 딸을 승자 장수의 혼인관계로 맞이합니다.
                // 둘 다 담보였으면 정실 선택 시 아내가 정실, 성인 딸은
                // 측실이 됩니다. 성적 묘사 없이 가문·관계 수치만 반영.
                string rank = choice == "marry_primary"
                    ? "primary" : "secondary";
                var kinds = new List<string>();
                if (FamilyKind == "daughter_wife")
                {
                    kinds.Add("wife");
                    kinds.Add("daughter");
                }
                else kinds.Add(FamilyKind);
                string notes = "";
                var rankNames = new List<string>();
                for (int i = 0; i < kinds.Count; i++)
                {
                    string thisRank = i == 0 ? rank : "secondary";
                    notes += MarriageSystem.Marry(State,
                        FamilyWinnerOfficerId, FamilyOfficerId,
                        FamilyOriginFactionId, kinds[i], thisRank);
                    rankNames.Add(MarriageSystem.RankName(thisRank));
                }
                ClearFamilyHostage(20);
                State.AddRelation(FamilyWinnerFactionId,
                    FamilyOriginFactionId, 10);
                State.AddLoyalty(FamilyWinnerOfficerId, 3);
                // 원래 가문 장수에게는 원한이 남습니다.
                State.OfficerGrudgeFaction[FamilyOfficerId] =
                    FamilyWinnerFactionId;
                State.OfficerGrudge[FamilyOfficerId] = Math.Max(
                    State.GrudgeOf(FamilyOfficerId), 15);
                State.AddPairGrudge(FamilyOfficerId,
                    FamilyWinnerOfficerId, 15);
                Officer winnerOfficer = null;
                State.Data.OfficerById.TryGetValue(
                    FamilyWinnerOfficerId ?? "", out winnerOfficer);
                msg = L.F("stake_family_married",
                    winnerOfficer != null ? L.Name(winnerOfficer)
                        : winnerName,
                    officerName, kindName,
                    string.Join("/", rankNames.ToArray())) + notes;
            }
            else if (choice == "servant" && OfficerLife.HasRoom(State,FamilyWinnerOfficerId,FamilyKind == "daughter_wife" ? 2 : 1))
            {
                // 담보 가족 전원을 하인(가사 담당)으로 차지합니다.
                var kinds = new List<string>();
                if (FamilyKind == "daughter_wife")
                {
                    kinds.Add("wife");
                    kinds.Add("daughter");
                }
                else kinds.Add(FamilyKind);
                string duty = "";
                foreach (string kind in kinds)
                    duty = MarriageSystem.TakeCapturedAsServant(
                        State, FamilyWinnerOfficerId, FamilyOfficerId,
                        kind, rng);
                ClearFamilyHostage(-20);
                State.AddRelation(FamilyWinnerFactionId,
                    FamilyOriginFactionId, -15);
                State.OfficerGrudgeFaction[FamilyOfficerId] =
                    FamilyWinnerFactionId;
                State.OfficerGrudge[FamilyOfficerId] = Math.Max(
                    State.GrudgeOf(FamilyOfficerId), 30);
                State.AddPairGrudge(FamilyOfficerId,
                    FamilyWinnerOfficerId, 30 * kinds.Count);
                State.AddTrust(FamilyWinnerOfficerId,
                    -5 * kinds.Count);
                Officer winnerOfficer2 = null;
                State.Data.OfficerById.TryGetValue(
                    FamilyWinnerOfficerId ?? "", out winnerOfficer2);
                msg = L.F("capture_family_servant",
                    winnerOfficer2 != null ? L.Name(winnerOfficer2)
                        : winnerName,
                    officerName, kindName, duty);
            }
            else if (choice == "hold")
            {
                State.OfficerFamilyBond[FamilyOfficerId] =
                    Math.Max(-100, Math.Min(100,
                        SpyStakeDuel.FamilyBondOf(State,
                            FamilyOfficerId) - 10));
                State.AddRelation(FamilyWinnerFactionId,
                    FamilyOriginFactionId, -10);
                State.AddPairGrudge(FamilyOfficerId,
                    FamilyWinnerOfficerId, 10);
                msg = L.F("stake_family_held", winnerName, officerName,
                    kindName);
            }
            else // release
            {
                ClearFamilyHostage(15);
                // 담보를 좋게 놓아주면 승자 신뢰도가 회복됩니다.
                State.AddTrust(FamilyWinnerOfficerId, 5);
                State.AddPairGrudge(FamilyOfficerId,
                    FamilyWinnerOfficerId, -25);
                State.AddRelation(FamilyWinnerFactionId,
                    FamilyOriginFactionId, 15);
                msg = L.F("stake_family_released", winnerName,
                    officerName, kindName);
            }
            FamilyDecisionPending = false;
            State.AddLog(msg);
            State.Alerts.Add(msg);
            return msg;
        }

        private void ClearFamilyHostage(int bondDelta)
        {
            State.OfficerFamilyHeldBy.Remove(FamilyOfficerId);
            State.OfficerFamilyHostageKind.Remove(FamilyOfficerId);
            State.OfficerFamilyHostageSinceTurn.Remove(FamilyOfficerId);
            State.OfficerFamilyBond[FamilyOfficerId] =
                Math.Max(-100, Math.Min(100,
                    SpyStakeDuel.FamilyBondOf(State, FamilyOfficerId) +
                    bondDelta));
        }
    }

    public static class SpyStakeDuel
    {
        public static int FamilyBondOf(GameState state, string officerId)
        {
            int v;
            return state != null && !string.IsNullOrEmpty(officerId) &&
                   state.OfficerFamilyBond.TryGetValue(officerId, out v)
                ? v : 0;
        }

        public static string FamilyKindName(string kind)
        {
            if (kind == "hostess") return "주점 접객인";
            if (kind == "daughter") return L.Get("stake_family_daughter");
            if (kind == "wife") return L.Get("stake_family_wife");
            if (kind == "daughter_wife")
                return L.Get("stake_family_both");
            return L.Get("stake_family_generic");
        }

        public static int FamilyRansomAmount(string kind)
        {
            if (kind == "daughter_wife") return 1000;
            if (kind == "wife") return 700;
            return 500;
        }

        /// <summary>
        /// 내정 수행 후 드물게 적국 첩자 조우를 대기열에 넣습니다.
        /// 치안 명령에서 가장 자주, 다른 내정에서도 드물게 발생합니다.
        /// </summary>
        public static bool TryRollEncounter(GameState state,
            string factionId, string cityId, Officer executor,
            GameState.CityCommand command, Random rng)
        {
            if (rng == null) rng = new Random();
            if (state == null || state.GameOver || executor == null ||
                factionId != state.PlayerFactionId ||
                string.IsNullOrEmpty(cityId)) return false;
            CityState cs;
            if (!state.Cities.TryGetValue(cityId, out cs) ||
                cs.OwnerFactionId != factionId) return false;
            foreach (PendingSpyEncounter pending in
                     state.PendingSpyEncounters)
                if (pending.CityId == cityId &&
                    pending.Turn == state.TurnCount)
                    return false;

            double chance;
            switch (command)
            {
                case GameState.CityCommand.Pacify: chance = 0.05; break;
                case GameState.CityCommand.Conscript: chance = 0.01; break;
                default: chance = 0.025; break;
            }
            if (cs.Security < 60)
                chance += Math.Min(0.03, (60 - cs.Security) / 2000.0);
            bool border = HasHostileNeighbor(state, cs);
            if (border) chance += 0.02;
            chance = Math.Min(0.09, chance);
            if (rng.NextDouble() >= chance) return false;

            Officer spy = PickSpyOfficer(state, cs, rng);
            if (spy == null) return false;
            string spyFaction;
            if (!state.OfficerFaction.TryGetValue(spy.id, out spyFaction))
                return false;
            var encounter = new PendingSpyEncounter
            {
                CityId = cityId,
                ExecutorOfficerId = executor.id,
                SpyOfficerId = spy.id,
                SpyFactionId = spyFaction,
                Command = command.ToString(),
                Turn = state.TurnCount,
            };
            state.PendingSpyEncounters.Add(encounter);
            string msg = L.F("log_spy_encounter",
                L.Name(cs.Def), L.Name(executor), L.Name(spy),
                state.FactionName(spyFaction));
            state.AddLog(msg);
            state.Alerts.Add(msg);
            return true;
        }

        private static bool IsHostileFaction(GameState state,
            string factionId)
        {
            FactionState f;
            return !string.IsNullOrEmpty(factionId) &&
                   factionId != state.PlayerFactionId &&
                   factionId != "Neutral" &&
                   state.Factions.TryGetValue(factionId, out f) &&
                   f.Alive &&
                   !state.AreAllied(state.PlayerFactionId, factionId);
        }

        private static bool HasHostileNeighbor(GameState state,
            CityState cs)
        {
            if (cs.Def.connections == null) return false;
            foreach (CityConnection conn in cs.Def.connections)
            {
                CityState other;
                if (state.Cities.TryGetValue(conn.to, out other) &&
                    IsHostileFaction(state, other.OwnerFactionId))
                    return true;
            }
            return false;
        }

        private static Officer PickSpyOfficer(GameState state,
            CityState cs, Random rng)
        {
            var candidates = new List<Officer>();
            var weights = new List<int>();

            // 1순위: 실제로 이 도시에 정찰 방문 중인 적국 장수
            foreach (OfficerVisit visit in state.OfficerVisits)
            {
                if (visit.CityId != cs.Id || visit.Reason != "scout")
                    continue;
                string factionId;
                Officer officer;
                if (!state.OfficerFaction.TryGetValue(visit.OfficerId,
                        out factionId) ||
                    !IsHostileFaction(state, factionId) ||
                    !state.Data.OfficerById.TryGetValue(visit.OfficerId,
                        out officer))
                    continue;
                AddCandidate(state, candidates, weights, officer);
            }
            // 2순위: 인접 적 도시 장수
            if (candidates.Count == 0 && cs.Def.connections != null)
            {
                var neighborCities = new HashSet<string>();
                foreach (CityConnection conn in cs.Def.connections)
                {
                    CityState other;
                    if (state.Cities.TryGetValue(conn.to, out other) &&
                        IsHostileFaction(state, other.OwnerFactionId))
                        neighborCities.Add(conn.to);
                }
                foreach (KeyValuePair<string, string> kv in
                         state.OfficerCity)
                {
                    if (!neighborCities.Contains(kv.Value)) continue;
                    string factionId;
                    Officer officer;
                    if (!state.OfficerFaction.TryGetValue(kv.Key,
                            out factionId) ||
                        !IsHostileFaction(state, factionId) ||
                        !state.Data.OfficerById.TryGetValue(kv.Key,
                            out officer))
                        continue;
                    AddCandidate(state, candidates, weights, officer);
                }
            }
            if (candidates.Count == 0) return null;
            int total = 0;
            foreach (int w in weights) total += w;
            int roll = rng.Next(Math.Max(1, total));
            for (int i = 0; i < candidates.Count; i++)
            {
                roll -= weights[i];
                if (roll < 0) return candidates[i];
            }
            return candidates[candidates.Count - 1];
        }

        private static void AddCandidate(GameState state,
            List<Officer> candidates, List<int> weights, Officer officer)
        {
            if (officer == null || candidates.Contains(officer)) return;
            if (state.DeadOfficers.Contains(officer.id) ||
                state.PrisonerOf.ContainsKey(officer.id) ||
                state.IsOfficerAway(officer.id))
                return;
            string factionId;
            FactionState faction;
            if (state.OfficerFaction.TryGetValue(officer.id,
                    out factionId) &&
                state.Factions.TryGetValue(factionId, out faction) &&
                faction.RulerOfficerId == officer.id)
                return; // 군주는 첩자로 직접 오지 않습니다
            candidates.Add(officer);
            weights.Add(20 + state.EffectiveIntelligence(officer));
        }
    }
}
