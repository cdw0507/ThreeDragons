using System;
using System.Collections.Generic;
using ThreeDragons.Core;
using ThreeDragons.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ThreeDragons.UI
{
    /// <summary>자문 분야: 군사=군사 조언, 모사=외교·계략·인사.</summary>
    public enum CounselDomain { Military, Civil }

    /// <summary>자문 한 건: 조언자, 대사, 추천 선택지 키, 품질.</summary>
    public class CounselAdvice
    {
        public Officer Advisor;
        public string RoleLabel;      // 군사 / 모사
        public string Text;
        public string RecommendedKey; // 선택지 키 (배지 표시용)
        public int Quality;           // 지력·정치 기반 0~100+
        public bool Concrete { get { return Quality >= 85; } }
        public bool Vague { get { return Quality < 70; } }
    }

    /// <summary>
    /// 군사·모사 자문 시스템.
    /// - 설정 "자문 표시"가 켜져 있을 때만(기본 켜짐) 조언합니다.
    /// - 군사(1명)/모사(최대 3명)가 지정돼 있고, 결정이 이뤄지는
    ///   도시(플레이어 장수/군주가 있는 도시 또는 결정 대상 도시)에
    ///   같은 도시에 있을 때만 조언합니다. 다른 도시에 있으면
    ///   "자문 없음: 군사 ○○는 ○○에 있음"만 작게 표시합니다.
    /// - 조언 품질은 지력·정치 비례: 높으면 성공률·예상 손실 등
    ///   구체적 수치와 추천 선택지, 낮으면 막연하거나 가끔 틀립니다.
    /// - 우선순위: 같은 도시 군사(전투·부재 아님) → 공적 최다 모사.
    ///   군사가 전투 중이거나 부재중이면 공적 많은 모사가 대신합니다.
    /// - 자동 결과 예측(탐색 인재 발견, 등용·귀순, 외교 제안,
    ///   계략, 첩보 발각): 실제 결과를 먼저 판정해 두고 조언자
    ///   지력만큼의 확률로 맞힙니다. 지력 100이면 100% 정확합니다.
    /// - 표시는 결정 패널 안 초상화 칩 + 추천 배지, 그리고
    ///   두루마리 대사 한 줄(꾹 누르기 빨리감기·건너뛰기 존중,
    ///   같은 턴 같은 상황은 한 번만). 게임 흐름을 막지 않습니다.
    /// - 플레이어 본인이 군사/모사면 본인은 제외하고 다른
    ///   군사·모사가 조언합니다.
    /// </summary>
    public static class AdvisorCounsel
    {
        public static bool Enabled
        {
            get
            {
                GameSettings.Load();
                return GameSettings.AdvisorEnabled;
            }
        }

        // 같은 턴 같은 상황 대사 반복 방지: 상황키 -> 마지막 턴
        private static readonly Dictionary<string, int> _spokenTurn =
            new Dictionary<string, int>();

        /// <summary>결정이 이뤄지는 도시: 명시 도시 > 플레이어 장수
        /// 도시 > 군주 도시 > 수도/첫 도시.</summary>
        public static string DecisionCityId(GameState state,
            string explicitCityId)
        {
            if (state == null) return explicitCityId;
            if (!string.IsNullOrEmpty(explicitCityId) &&
                state.Cities.ContainsKey(explicitCityId))
                return explicitCityId;
            string cityId;
            if (!string.IsNullOrEmpty(state.PlayerOfficerId) &&
                state.OfficerCity.TryGetValue(state.PlayerOfficerId,
                    out cityId))
                return cityId;
            Officer ruler = state.RulerOf(state.PlayerFactionId);
            if (ruler != null &&
                state.OfficerCity.TryGetValue(ruler.id, out cityId))
                return cityId;
            List<CityState> mine = state.CitiesOf(state.PlayerFactionId);
            return mine.Count > 0 ? mine[0].Id : null;
        }

        private class Candidate
        {
            public Officer Officer;
            public string Role;
            public int Quality;
            public int Merit;
            public bool Present;
            public string CityId;
        }

        private static int QualityOf(GameState state, Officer o,
            CounselDomain domain)
        {
            int intel = state.EffectiveIntelligence(o);
            if (domain == CounselDomain.Military)
                return (int)(intel * 0.7f +
                    state.EffectiveStat(o, "leadership") * 0.3f);
            return (int)(intel * 0.6f +
                state.EffectiveStat(o, "politics") * 0.4f);
        }

        private static List<Candidate> Candidates(GameState state,
            CounselDomain domain, string decisionCityId)
        {
            var result = new List<Candidate>();
            if (state == null || state.PlayerFaction == null)
                return result;
            FactionState faction = state.PlayerFaction;
            var seen = new HashSet<string>();
            // 군사: 전투 중(출정 부재)·병·다른 도시면 조언 불가.
            // 그때는 공적 최다 모사가 대신 조언합니다(군사 대행).
            Officer strategist = DiplomacyAdvisor.OfficerById(state,
                faction.StrategistOfficerId);
            AddCandidate(result, seen, state, strategist, "군사",
                domain, decisionCityId);
            Officer acting =
                DiplomacyAdvisor.ActingStrategist(state, faction);
            foreach (Officer advisor in
                     DiplomacyAdvisor.Advisors(state, faction))
                AddCandidate(result, seen, state, advisor,
                    acting != null && advisor.id == acting.id
                        ? "군사 대행(모사)" : "모사",
                    domain, decisionCityId);
            return result;
        }

        private static void AddCandidate(List<Candidate> result,
            HashSet<string> seen, GameState state, Officer o,
            string role, CounselDomain domain, string decisionCityId)
        {
            if (o == null || seen.Contains(o.id)) return;
            seen.Add(o.id);
            // 본인(플레이어 장수)과 군주는 자기 자신에게 조언하지 않음
            if (state.IsPlayerOfficer(o.id)) return;
            Officer ruler = state.RulerOf(state.PlayerFactionId);
            if (ruler != null && ruler.id == o.id) return;
            string owner;
            if (!state.OfficerFaction.TryGetValue(o.id, out owner) ||
                owner != state.PlayerFactionId) return;
            if (state.DeadOfficers.Contains(o.id) ||
                state.PrisonerOf.ContainsKey(o.id)) return;
            string cityId;
            state.OfficerCity.TryGetValue(o.id, out cityId);
            bool present = !string.IsNullOrEmpty(decisionCityId) &&
                cityId == decisionCityId &&
                EconomyUnits.IllnessOf(state, o.id) < 2 &&
                !state.IsOfficerAway(o.id);
            result.Add(new Candidate
            {
                Officer = o,
                Role = role,
                Quality = QualityOf(state, o, domain),
                Merit = state.MeritOf(o.id),
                Present = present,
                CityId = cityId,
            });
        }

        /// <summary>
        /// 같은 도시에 있는 군사·모사 중 분야에 맞는 조언자를 고릅니다.
        /// 군사 분야는 군사 우선, 외교·인사 분야는 모사 우선(품질순).
        /// 없으면 null이고 absentNote에 이유가 담깁니다.
        /// </summary>
        public static CounselAdvice Pick(GameState state,
            CounselDomain domain, string explicitCityId,
            out string absentNote)
        {
            absentNote = null;
            if (!Enabled || state == null) return null;
            string cityId = DecisionCityId(state, explicitCityId);
            List<Candidate> candidates = Candidates(state, domain, cityId);
            Candidate best = null;
            foreach (Candidate c in candidates)
            {
                if (!c.Present) continue;
                if (best == null || Better(c, best, domain)) best = c;
            }
            if (best != null)
                return new CounselAdvice
                {
                    Advisor = best.Officer,
                    RoleLabel = best.Role,
                    Quality = best.Quality,
                };
            // 자문 없음 안내
            if (candidates.Count == 0)
                absentNote = "자문 없음: 군사·모사가 지정되지 않았습니다" +
                    " (외교 화면에서 지정)";
            else
            {
                Candidate first = candidates[0];
                string where = "다른 곳";
                CityState cs;
                if (!string.IsNullOrEmpty(first.CityId) &&
                    state.Cities.TryGetValue(first.CityId, out cs))
                    where = L.Name(cs.Def);
                absentNote = "자문 없음: " + first.Role + " " +
                    L.Name(first.Officer) + "는 " + where +
                    "에 있습니다 (같은 도시에 있어야 조언 가능)";
            }
            return null;
        }

        private static bool Better(Candidate a, Candidate b,
            CounselDomain domain)
        {
            // 우선순위: 같은 도시 군사(전투·부재 아님) →
            // 공적 최다 모사(동률이면 자문 품질순).
            bool aStrat = a.Role == "군사";
            bool bStrat = b.Role == "군사";
            if (aStrat != bStrat) return aStrat;
            if (a.Merit != b.Merit) return a.Merit > b.Merit;
            return a.Quality > b.Quality;
        }

        // 예측 캐시: 결과 키 -> 예측값 (같은 턴 다시 열어도 동일)
        private static readonly Dictionary<string, bool> _predictions =
            new Dictionary<string, bool>();
        private static readonly System.Random _predictRng =
            new System.Random();

        /// <summary>
        /// 자동 결과 예측. 실제 결과를 먼저 판정해 보관하고
        /// (명령 실행 시 소비), 조언자 지력만큼의 확률로 그 결과를
        /// 맞혀 말합니다. 지력 100 이상이면 항상 정확합니다.
        /// 반환값은 예측 문장입니다.
        /// </summary>
        public static string Predict(GameState state,
            CounselAdvice advice, string outcomeKey, int chancePercent,
            string yesText, string noText)
        {
            if (state == null || advice == null || advice.Advisor == null)
                return "";
            bool actual = state.PreRollOutcome(outcomeKey,
                chancePercent, _predictRng);
            bool predicted;
            if (!_predictions.TryGetValue(outcomeKey, out predicted))
            {
                int intel = Math.Max(0, Math.Min(100,
                    state.EffectiveIntelligence(advice.Advisor)));
                predicted = _predictRng.Next(100) < intel
                    ? actual : !actual;
                _predictions[outcomeKey] = predicted;
            }
            int accuracy = Math.Max(0, Math.Min(100,
                state.EffectiveIntelligence(advice.Advisor)));
            return " 예측: " + (predicted ? yesText : noText) +
                " (지력 " + accuracy + ", 정확도 약 " + accuracy + "%)";
        }

        /// <summary>품질이 낮으면 가끔 틀린 추천을 합니다(같은 턴·
        /// 상황에서는 결정적으로 고정).</summary>
        private static bool ShouldErr(CounselAdvice advice,
            GameState state, string contextKey)
        {
            if (advice == null || advice.Quality >= 55) return false;
            int hash = Math.Abs((contextKey ?? "").GetHashCode() +
                state.TurnCount * 31 +
                (advice.Advisor != null
                    ? advice.Advisor.id.GetHashCode() : 0));
            return hash % 100 < 40;
        }

        /// <summary>
        /// 확률 추정값: 조언자 지력 100이면 실제 확률 그대로,
        /// 낮을수록 오차 범위가 커집니다(±(100-지력)/2%p, 대상별 고정).
        /// </summary>
        public static int Estimate(GameState state,
            CounselAdvice advice, int truePercent, string seedKey)
        {
            if (advice == null || advice.Advisor == null)
                return truePercent;
            int intel = Math.Max(0, Math.Min(100,
                state.EffectiveIntelligence(advice.Advisor)));
            int margin = (100 - intel) / 2;
            if (margin == 0) return truePercent;
            int hash = Math.Abs((seedKey ?? "").GetHashCode() +
                state.TurnCount * 13);
            int error = (hash % (margin * 2 + 1)) - margin;
            return Math.Max(0, Math.Min(100, truePercent + error));
        }

        // ---------- 표시 ----------

        /// <summary>추천 선택지 라벨에 배지를 붙입니다.</summary>
        public static string Badge(string label, CounselAdvice advice,
            string key)
        {
            if (advice != null && !string.IsNullOrEmpty(key) &&
                advice.RecommendedKey == key)
                return "★자문 추천 · " + label;
            return label;
        }

        /// <summary>스크롤 목록 안에 자문 칩(초상화+조언) 행을 추가.</summary>
        public static void AddChip(RectTransform content,
            CounselAdvice advice, string absentNote)
        {
            if (content == null || !Enabled) return;
            if (advice == null)
            {
                if (string.IsNullOrEmpty(absentNote)) return;
                RectTransform note = UiFactory.CreatePanel(content,
                    "CounselAbsent", UiFactory.Panel);
                note.sizeDelta = new Vector2(0f, 36f);
                LayoutElement noteLayout =
                    note.gameObject.AddComponent<LayoutElement>();
                noteLayout.preferredHeight = 36f;
                Text noteText = UiFactory.CreateText(note, "Text",
                    absentNote, 15, UiFactory.TextSub,
                    TextAnchor.MiddleLeft);
                UiFactory.SetRect(noteText.rectTransform,
                    new Vector2(0f, 0f), new Vector2(1f, 1f),
                    new Vector2(14f, 0f), new Vector2(-14f, 0f), true);
                return;
            }
            RectTransform row = UiFactory.CreatePanel(content,
                "CounselChip", new Color(0.24f, 0.20f, 0.12f, 1f));
            row.sizeDelta = new Vector2(0f, 76f);
            LayoutElement layout =
                row.gameObject.AddComponent<LayoutElement>();
            layout.preferredHeight = 76f;
            OfficerPortraitView portrait = OfficerPortraits.Create(
                row, advice.Advisor, 64f);
            RectTransform prt = portrait.Rect;
            prt.anchorMin = prt.anchorMax = new Vector2(0f, 0.5f);
            prt.pivot = new Vector2(0f, 0.5f);
            prt.anchoredPosition = new Vector2(6f, 0f);
            Text text = UiFactory.CreateText(row, "Text",
                advice.RoleLabel + " " + L.Name(advice.Advisor) +
                "의 자문: " + advice.Text, 17, UiFactory.TextMain,
                TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiFactory.SetRect(text.rectTransform,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(80f, 4f), new Vector2(-12f, -4f), true);
        }

        /// <summary>절대 좌표 패널(도시 패널 등)용 자문 칩.
        /// y는 위쪽 기준 커서, 반환값은 사용한 높이.</summary>
        public static float AddChipAt(RectTransform panel,
            CounselAdvice advice, string absentNote, float y)
        {
            if (panel == null || !Enabled) return 0f;
            if (advice == null)
            {
                if (string.IsNullOrEmpty(absentNote)) return 0f;
                Text note = UiFactory.CreateText(panel, "CounselAbsent",
                    absentNote, 14, UiFactory.TextSub,
                    TextAnchor.MiddleLeft);
                note.horizontalOverflow = HorizontalWrapMode.Wrap;
                UiFactory.SetRect(note.rectTransform,
                    new Vector2(0f, 1f), new Vector2(1f, 1f),
                    new Vector2(16f, y), new Vector2(-16f, 30f), true);
                return 34f;
            }
            RectTransform row = UiFactory.CreatePanel(panel,
                "CounselChip", new Color(0.24f, 0.20f, 0.12f, 1f));
            UiFactory.SetRect(row, new Vector2(0f, 1f),
                new Vector2(1f, 1f), new Vector2(16f, y),
                new Vector2(-16f, 88f), true);
            OfficerPortraitView portrait = OfficerPortraits.Create(
                row, advice.Advisor, 72f);
            RectTransform prt = portrait.Rect;
            prt.anchorMin = prt.anchorMax = new Vector2(0f, 0.5f);
            prt.pivot = new Vector2(0f, 0.5f);
            prt.anchoredPosition = new Vector2(6f, 0f);
            Text text = UiFactory.CreateText(row, "Text",
                advice.RoleLabel + " " + L.Name(advice.Advisor) +
                "의 자문: " + advice.Text, 16, UiFactory.TextMain,
                TextAnchor.MiddleLeft);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            UiFactory.SetRect(text.rectTransform,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(86f, 4f), new Vector2(-10f, -4f), true);
            return 94f;
        }

        /// <summary>두루마리 대사 한 줄로 조언을 말합니다. 같은 턴
        /// 같은 상황은 한 번만, 꾹 누르기 빨리감기·건너뛰기 존중.</summary>
        public static void Speak(RectTransform parent,
            CounselAdvice advice, GameState state, string contextKey)
        {
            if (parent == null || advice == null || state == null ||
                !Enabled) return;
            int lastTurn;
            if (_spokenTurn.TryGetValue(contextKey, out lastTurn) &&
                lastTurn == state.TurnCount) return;
            _spokenTurn[contextKey] = state.TurnCount;
            DialogueScroll.Show(parent, new List<DialogueLine>
            {
                new DialogueLine(advice.Advisor,
                    "(" + advice.RoleLabel + " 자문) " + advice.Text),
            });
        }

        // ---------- 상황별 조언 ----------

        /// <summary>포로 처우: 등용/석방/몸값/처형 추천.</summary>
        public static CounselAdvice Prisoner(GameState state,
            Officer prisoner, out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Civil,
                null, out absentNote);
            if (advice == null || prisoner == null) return advice;
            int chance = state.PrisonerRecruitChance(
                state.PlayerFactionId, prisoner);
            int total = GameState.TotalStats(prisoner);
            string origin;
            state.PrisonerOrigin.TryGetValue(prisoner.id, out origin);
            int relation = string.IsNullOrEmpty(origin) ? 0
                : state.GetRelation(state.PlayerFactionId, origin);
            FactionState originState = null;
            bool originAlive = !string.IsNullOrEmpty(origin) &&
                state.Factions.TryGetValue(origin, out originState) &&
                originState.Alive;
            int ransom = state.PrisonerRansomAmount(prisoner);
            string rec;
            if (chance >= 40 || (total >= 380 && chance >= 25))
                rec = "recruit";
            else if (prisoner.stats != null &&
                     prisoner.stats.might >= 90 && chance < 20 &&
                     relation <= -60)
                rec = "execute";
            else if (originAlive && originState.Gold >= ransom)
                rec = "ransom";
            else
                rec = "release";
            if (ShouldErr(advice, state, "prisoner_" + prisoner.id))
                rec = rec == "recruit" ? "release" : "recruit";
            advice.RecommendedKey = rec;
            string recText = rec == "recruit" ? "등용을 시도하시는 게"
                : rec == "ransom" ? "몸값을 받고 돌려보내시는 게"
                : rec == "execute" ? "처형해 후환을 끊으시는 게"
                : "석방해 인심을 얻으시는 게";
            if (advice.Concrete)
                advice.Text = L.Name(prisoner) + "의 귀순 확률은 약 " +
                    chance + "%, 능력 합 " + total + ", 몸값은 자금 " +
                    ransom + "입니다. 원래 세력과 우호도는 " + relation +
                    "이니, " + recText + " 좋겠습니다.";
            else if (!advice.Vague)
                advice.Text = L.Name(prisoner) + "의 귀순 확률은 약 " +
                    chance + "%로 보입니다. " + recText + " 좋겠습니다.";
            else
                advice.Text = L.Name(prisoner) +
                    "은(는) 쉽게 마음을 열 것 같지 않습니다. " +
                    recText + " 어떻겠습니까?";
            advice.Text += Predict(state, advice,
                GameState.PrisonerOutcomeKey(state.TurnCount,
                    prisoner.id), chance,
                "등용하면 귀순할 것입니다.",
                "등용해도 귀순하지 않을 것입니다.");
            return advice;
        }

        public static string Shortage(City to,int days,int need,int stock)
        {
            string supply=stock==0?"창고가 비었습니다.":$"창고에 남은 군량은 {stock}입니다.";
            return $"{L.Name(to)}까지 {days}일, 필요한 군량은 {need}입니다. {supply} 지금은 출진할 수 없습니다. (부족 {need-stock})";
        }

        public static CounselAdvice War(GameState state, CityState from,
            CityState to, out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Military,
                from != null ? from.Id : null, out absentNote);
            if (advice == null || from == null || to == null)
                return advice;
            int sent = Math.Max(1, from.Troops * 2 / 3);
            var road=CampaignRoad.Get(from.Def,to.Def);
            int need=Journey.Rations(sent,road.ArmyDays);
            int stock=state.Provisions(from);
            if(stock<need){
                advice.Text=Shortage(to.Def,road.ArmyDays,need,stock);
                advice.RecommendedKey="wait";
                return advice;
            }
            int defenderTroops = to.OwnerFactionId == "Neutral"
                ? Math.Max(1, GameState.MilitiaTroops(to))
                : Math.Max(1, to.Troops);
            Officer atk = SpyDispatch.Commander(state, from.Id,
                state.PlayerFactionId, true);
            Officer def = SpyDispatch.Commander(state, to.Id, to.OwnerFactionId, false, from.Id);
            float atkPower = sent * (atk != null
                ? state.EffectiveBattlePower(atk) : 120);
            float defPower = defenderTroops * (def != null
                ? state.EffectiveBattlePower(def) : 100) * 1.25f;
            float ratio = defPower > 0 ? atkPower / defPower : 2f;
            int win = (int)Math.Max(8, Math.Min(94,
                50 + (ratio - 1f) * 45f));
            int loss = (int)(sent * (win >= 60 ? 0.16f
                : win >= 45 ? 0.28f : 0.42f));
            string rec = win >= 55 ? "attack" : "wait";
            if (ShouldErr(advice, state,
                    "war_" + from.Id + "_" + to.Id))
                rec = rec == "attack" ? "wait" : "attack";
            advice.RecommendedKey = rec;
            string recText = rec == "attack"
                ? "지금 치시는 게 좋겠습니다."
                : "병력을 더 모은 뒤 치시는 게 좋겠습니다.";
            if (advice.Concrete)
                advice.Text = L.Name(to.Def) + " 공략 승률은 약 " + win +
                    "%, 출병 " + sent + "명 중 예상 손실은 약 " + loss +
                    "명입니다(수비 " + defenderTroops + "명, 수비 보정 포함). " +
                    recText;
            else if (!advice.Vague)
                advice.Text = L.Name(to.Def) + "의 수비는 " +
                    defenderTroops + "명, 승률은 대략 " + win +
                    "%로 봅니다. " + recText;
            else
                advice.Text = L.Name(to.Def) +
                    (win >= 55 ? "은(는) 지금이 기회로 보입니다. "
                               : "은(는) 수비가 단단해 보입니다. ") +
                    recText;
            return advice;
        }

        /// <summary>등용: 가장 값어치 있는 재야 장수 추천.</summary>
        public static CounselAdvice Recruit(GameState state,
            out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Civil,
                null, out absentNote);
            if (advice == null) return null;
            Officer best = null;
            int bestScore = int.MinValue, bestChance = 0, bestCost = 0;
            foreach (Officer o in state.FreeOfficers())
            {
                int cost = state.RecruitCostFor(
                    state.PlayerFactionId, o);
                int chance = state.RecruitChance(
                    state.PlayerFactionId, o, cost);
                if (chance <= 0) continue;
                int score = GameState.TotalStats(o) * chance / 100 -
                    cost / 10;
                if (score > bestScore)
                {
                    bestScore = score; best = o;
                    bestChance = chance; bestCost = cost;
                }
            }
            if (best == null)
            {
                advice.Text = "지금은 눈에 띄는 재야 인재가 없습니다.";
                return advice;
            }
            advice.RecommendedKey = best.id;
            if (advice.Concrete)
                advice.Text = "재야 중에서는 " + L.Name(best) +
                    "이(가) 가장 값어치가 있습니다. 능력 합 " +
                    GameState.TotalStats(best) + ", 등용 확률 약 " +
                    bestChance + "%, 비용 자금 " + bestCost + "입니다.";
            else if (!advice.Vague)
                advice.Text = L.Name(best) +
                    "을(를) 먼저 등용해 보시지요. 확률은 약 " +
                    bestChance + "%입니다.";
            else
                advice.Text = L.Name(best) +
                    "이라는 이름이 요즘 자주 들립니다. 한번 불러 보시지요.";
            advice.Text += Predict(state, advice,
                GameState.RecruitOutcomeKey(state.TurnCount, best.id),
                bestChance,
                L.Name(best) + "이(가) 응할 것입니다.",
                L.Name(best) + "이(가) 거절할 것입니다.");
            return advice;
        }

        /// <summary>거병: 가장 유리한 빈도시 추천.</summary>
        public static CounselAdvice RaiseBanner(GameState state,
            out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Military,
                null, out absentNote);
            if (advice == null) return null;
            Officer bestOfficer = null;
            CityState bestCity = null;
            int bestMargin = int.MinValue;
            foreach (Officer o in state.FreeOfficers())
            {
                CityState target = state.BestRaiseBannerCity(o.id);
                if (target == null) continue;
                int margin = OfficerLife.PrivateTroopsOf(state, o.id) -
                    GameState.MilitiaTroops(target);
                if (margin > bestMargin)
                {
                    bestMargin = margin;
                    bestOfficer = o;
                    bestCity = target;
                }
            }
            if (bestOfficer == null)
            {
                advice.Text = "지금 거병할 만한 빈도시와 사병이 " +
                    "맞아떨어지지 않습니다.";
                return advice;
            }
            advice.RecommendedKey = bestOfficer.id;
            if (!advice.Vague)
                advice.Text = L.Name(bestOfficer) + "이(가) " +
                    L.Name(bestCity.Def) + "에서 거병하면 민병대 " +
                    GameState.MilitiaTroops(bestCity) +
                    "명을 상대하게 됩니다. 사병 우세는 약 " +
                    Math.Max(0, bestMargin) + "명입니다.";
            else
                advice.Text = L.Name(bestCity.Def) +
                    " 쪽이 비어 있어 거병하기 좋아 보입니다.";
            return advice;
        }

        /// <summary>외교: 추천 제안/위협 세력 조언.</summary>
        public static CounselAdvice Diplomacy(GameState state,
            out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Civil,
                null, out absentNote);
            if (advice == null) return null;
            List<DiplomacyRecommendation> recs =
                DiplomacyAdvisor.Recommendations(state,
                    state.PlayerFactionId);
            int wars = DiplomacyAdvisor.WarCount(state,
                state.PlayerFactionId);
            if (recs.Count > 0)
            {
                DiplomacyRecommendation rec = recs[0];
                advice.RecommendedKey = rec.TargetFactionId;
                if (!advice.Vague)
                    advice.Text = state.FactionName(rec.TargetFactionId) +
                        "과의 외교가 급합니다. 성공 확률은 약 " +
                        rec.Chance + "%" +
                        (wars >= 2
                            ? ", 지금 " + wars + "개 세력과 전쟁 중이라 다면전을 피해야 합니다."
                            : "입니다.");
                else
                    advice.Text = state.FactionName(rec.TargetFactionId) +
                        " 쪽과 먼저 손을 잡는 게 좋겠습니다.";
                if (!rec.IsGift)
                    advice.Text += Predict(state, advice,
                        GameState.DiplomacyOutcomeKey(state.TurnCount,
                            state.PlayerFactionId, rec.TargetFactionId,
                            rec.Kind), rec.Chance,
                        "제안을 받아들일 것입니다.",
                        "제안을 거절할 것입니다.");
                return advice;
            }
            advice.Text = wars >= 2
                ? "여러 세력과 동시에 싸우고 있습니다. 한쪽과 강화를 서두르시지요."
                : "당장 급한 외교 사안은 없습니다. 선물로 우호도를 쌓아 두시지요.";
            return advice;
        }

        /// <summary>
        /// 외교 조건 자문: 돈·쌀·명품·혼인 조건을 바꿀 때마다
        /// 받아들일 가능성, 부족한 정도, 과한지, 추천 조건을 말합니다.
        /// 수치 추정은 지력 비례로 정확해지고(지력 100이면 정확),
        /// 수락 여부 예측도 지력만큼의 확률로 맞힙니다.
        /// 우선순위는 동일: 같은 도시 군사 → 공적 최다 모사.
        /// </summary>
        public static CounselAdvice DiplomacyOffer(GameState state,
            string toId, DiplomacyKind kind,
            GameState.DiplomacyOfferTerms offer, out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Civil,
                null, out absentNote);
            if (advice == null) return null;
            if (offer == null)
                offer = new GameState.DiplomacyOfferTerms();
            int required, baseChance;
            int chance = state.OfferChance(state.PlayerFactionId,
                toId, kind, offer, out required, out baseChance);
            int value = state.OfferValuePoints(
                state.PlayerFactionId, offer);
            int intel = Math.Max(0, Math.Min(100,
                state.EffectiveIntelligence(advice.Advisor)));
            // 추정 오차: 지력 100이면 0, 낮을수록 커짐 (조건별 고정)
            int margin = (100 - intel) / 2;
            int hash = Math.Abs((toId + kind + offer.Signature())
                .GetHashCode() + state.TurnCount * 17);
            int error = margin == 0 ? 0
                : (hash % (margin * 2 + 1)) - margin;
            int estChance = Math.Max(0, Math.Min(100, chance + error));
            int estRequired = Math.Max(0, required - error);
            int shortage = estRequired - value;
            string kindName = kind == DiplomacyKind.Alliance ? "동맹"
                : kind == DiplomacyKind.NonAggression ? "불가침"
                : "강화";
            string verdict;
            if (shortage > 0)
                verdict = "조건이 약 " + shortage +
                    "점 부족합니다(자금으로 약 " + shortage * 25 +
                    " 더 필요).";
            else if (value > estRequired + 15)
                verdict = "조건이 약 " + (value - estRequired) +
                    "점 과합니다. 조금 줄여도 되겠습니다.";
            else
                verdict = "조건이 적당합니다.";
            // 추천 조건: 부족분을 자금으로 채우는 가장 싼 조합
            string recommend;
            if (estRequired <= 0)
                recommend = "추천 조건: 조건 없이 제안해도 됩니다.";
            else
            {
                int recGold = (int)Math.Ceiling(
                    estRequired * 25 / 100f) * 100;
                recommend = "추천 조건: 자금 " + recGold +
                    " 정도면 충분합니다" +
                    (state.PlayerFaction != null &&
                     state.PlayerFaction.Gold < recGold
                        ? "(자금이 모자라면 쌀·명품·혼인으로 메우시지요)."
                        : ".");
            }
            advice.Text = state.FactionName(toId) + " " + kindName +
                " 제안, 현재 조건(가치 " + value +
                "점) 수락 가능성은 약 " + estChance + "%입니다. " +
                verdict + " " + recommend;
            advice.Text += Predict(state, advice,
                GameState.DiplomacyOfferOutcomeKey(state.TurnCount,
                    state.PlayerFactionId, toId, kind, offer), chance,
                "상대가 조건을 받아들일 것입니다.",
                "상대가 조건을 거절할 것입니다.");
            advice.RecommendedKey = shortage <= 0 &&
                value <= estRequired + 15 ? "offer_ok" : "offer_adjust";
            return advice;
        }

        /// <summary>칭왕/칭제: 반발 수치와 시기 조언.</summary>
        public static CounselAdvice Title(GameState state, bool emperor,
            out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Civil,
                null, out absentNote);
            if (advice == null) return null;
            FactionState faction = state.PlayerFaction;
            int cities = state.CitiesOf(faction.Id).Count;
            int provinces = state.ProvinceCountOf(faction.Id);
            bool ready = cities >= 6 || faction.DiplomaticTrust >= 0;
            string rec = ready ? "claim" : "wait";
            if (ShouldErr(advice, state, "title_" + emperor))
                rec = rec == "claim" ? "wait" : "claim";
            advice.RecommendedKey = rec;
            string what = emperor ? "칭제" : "칭왕";
            if (advice.Concrete)
                advice.Text = what + "하면 아군 충성도와 민심은 오르지만, " +
                    "다른 제후들과 우호도가 " +
                    (emperor ? "15~30" : "8~15") +
                    " 떨어집니다. 현재 도시 " + cities + "개, 주 " +
                    provinces + "개이니 " +
                    (rec == "claim" ? "지금 올려도 버틸 수 있습니다."
                                    : "조금 더 힘을 기른 뒤가 안전합니다.");
            else
                advice.Text = what + "의 명분은 섰습니다. " +
                    (rec == "claim"
                        ? "지금이 적기로 보입니다."
                        : "반발을 감당할 힘을 먼저 기르시지요.");
            return advice;
        }

        /// <summary>계략: 전쟁 중인 적·첩보 상황 조언.</summary>
        public static CounselAdvice Scheme(GameState state,
            out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Civil,
                null, out absentNote);
            if (advice == null) return null;
            FactionState worst = null;
            int worstThreat = -1;
            foreach (FactionState other in state.Factions.Values)
            {
                if (other.Id == state.PlayerFactionId ||
                    other.Id == "Neutral" || !other.Alive) continue;
                int threat = DiplomacyAdvisor.ThreatScore(state,
                    state.PlayerFactionId, other.Id);
                if (threat > worstThreat)
                {
                    worstThreat = threat;
                    worst = other;
                }
            }
            if (worst == null)
            {
                advice.Text = "계략을 쓸 상대가 마땅치 않습니다.";
                return advice;
            }
            advice.RecommendedKey = worst.Id;
            bool atWar = DiplomacyAdvisor.AtWar(state,
                state.PlayerFactionId, worst.Id);
            if (!advice.Vague)
                advice.Text = "가장 위협적인 상대는 " +
                    state.FactionName(worst.Id) + "(위협도 " +
                    worstThreat + ")입니다. " +
                    (atWar ? "전쟁 중이니 이간계로 동맹을 흔드는 게 좋겠습니다."
                           : "첩자를 보내 사정을 먼저 파악하시지요.");
            else
                advice.Text = state.FactionName(worst.Id) +
                    " 쪽을 먼저 흔들어 놓는 게 좋겠습니다.";
            // 계략 이혼 대상(적 세력 혼인)이 있으면 성공 여부 예측
            foreach (SpouseRecord spouse in state.OfficerSpouses)
            {
                string holderFaction;
                if (!state.OfficerFaction.TryGetValue(
                        spouse.HolderOfficerId, out holderFaction) ||
                    holderFaction != worst.Id) continue;
                int plotChance = MarriageSystem.PlotDivorceChance(
                    state, state.PlayerFactionId, spouse);
                int plotDetect = MarriageSystem
                    .PlotDivorceDetectChance(state,
                        state.PlayerFactionId, spouse);
                advice.Text += " 이혼 계략 예상 성공확률 약 " +
                    Estimate(state, advice, plotChance,
                        "plot_ok_" + spouse.HolderOfficerId) +
                    "%, 발각 위험 약 " +
                    Estimate(state, advice, plotDetect,
                        "plot_detect_" + spouse.HolderOfficerId) +
                    "%입니다(추천 대상: " +
                    state.FactionName(worst.Id) + ").";
                advice.Text += Predict(state, advice,
                    GameState.PlotOutcomeKey(state.TurnCount,
                        spouse.HolderOfficerId,
                        spouse.SpouseOfficerId ??
                            MarriageSystem.SpouseDisplayName(state,
                                spouse)),
                    plotChance,
                    "이혼 계략이 먹힐 것입니다.",
                    "이혼 계략이 먹히지 않을 것입니다.");
                break;
            }
            return advice;
        }

        /// <summary>내정·병종 투자: 유지비와 프리셋 추천.</summary>
        public static CounselAdvice Management(GameState state,
            out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Military,
                null, out absentNote);
            if (advice == null) return null;
            FactionState faction = state.PlayerFaction;
            int unitDue = (int)EconomyUnits.EstimatedUnitDue(state,
                faction);
            int autoDue = (int)EconomyUnits.EstimatedAutoDue(state,
                faction);
            int hostile = DiplomacyAdvisor.HostileNeighborCount(state,
                faction.Id);
            string preset;
            if (faction.Gold < 600) preset = "infantry";
            else if (faction.CavalryDiscount) preset = "cavalry";
            else if (hostile >= 3) preset = "archer";
            else if (hostile >= 1) preset = "balanced";
            else preset = "balanced";
            if (ShouldErr(advice, state, "management"))
                preset = preset == "balanced" ? "siege" : "balanced";
            advice.RecommendedKey = preset;
            int presetIdx = Array.IndexOf(EconomyUnits.PresetIds,
                preset);
            string presetName = presetIdx >= 0
                ? L.Get(EconomyUnits.PresetKeys[presetIdx]) : preset;
            if (advice.Concrete)
                advice.Text = "병종 유지비 월 약 " + unitDue +
                    ", 자동화 구독 월 약 " + autoDue + ", 보유 자금 " +
                    faction.Gold + "입니다. 적대 이웃이 " + hostile +
                    "곳이니 병종은 " + presetName +
                    " 구성을 권합니다.";
            else if (!advice.Vague)
                advice.Text = "유지비가 월 약 " + (unitDue + autoDue) +
                    " 듭니다. 병종은 " + presetName + "이 무난합니다.";
            else
                advice.Text = "병종 구성은 " + presetName +
                    " 쪽이 지금 형편에 맞아 보입니다.";
            return advice;
        }

        /// <summary>도시 명령 배정: 가장 급한 명령 추천.</summary>
        public static CounselAdvice CityCommand(GameState state,
            CityState city, out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Civil,
                city != null ? city.Id : null, out absentNote);
            if (advice == null || city == null) return advice;
            string key;
            string why;
            if (city.WaterDamage >= 25)
            {
                key = "Cultivate";
                why = "재해 피해가 " + city.WaterDamage +
                    "이라 치수·개간으로 쌀수입을 되살려야 합니다.";
            }
            else if (city.Security < 45)
            {
                key = "Pacify";
                why = "치안이 " + city.Security +
                    "이라 도적과 민심이 걱정됩니다.";
            }
            else if (city.Troops < city.TroopCap / 2)
            {
                key = "Conscript";
                why = "병력이 " + city.Troops + "/" + city.TroopCap +
                    "로 상한의 절반도 안 됩니다.";
            }
            else if (city.Training < 55f)
            {
                key = "Train";
                why = "훈련도가 " + (int)city.Training +
                    "이라 전투력이 아쉽습니다.";
            }
            else if (city.Commerce < 50)
            {
                key = "Commerce";
                why = "상업수치가 " + city.Commerce +
                    "이라 수입을 끌어올릴 여지가 큽니다.";
            }
            else if (city.Cultivation < 55)
            {
                key = "Cultivate";
                why = "개간수치가 " + city.Cultivation + "입니다.";
            }
            else
            {
                key = "Develop";
                why = "급한 곳은 없으니 개발로 도시를 키우시지요.";
            }
            advice.RecommendedKey = key;
            advice.Text = advice.Vague
                ? "이 도시는 손볼 곳이 몇 군데 보입니다."
                : why;
            // 탐색 자동 결과 예측: 인재 발견 여부
            if (!state.CityCommandDoneThisTurn(city,
                    GameState.CityCommand.Search))
            {
                int searchChance = state.SearchDiscoveryChance(
                    state.PlayerFactionId, city.Id);
                advice.Text += Predict(state, advice,
                    GameState.SearchOutcomeKey(state.TurnCount, city.Id),
                    searchChance,
                    "이번 탐색에서는 인재를 발견할 것입니다.",
                    "이번 탐색에서는 인재를 찾지 못할 것입니다.");
            }
            return advice;
        }

        /// <summary>첩보: 안전 베팅 기준 발각 여부 예측.
        /// 베팅하면 예측은 무효가 됩니다(실행 판정에서 폐기).</summary>
        public static CounselAdvice Spy(GameState state, string cityId,
            string targetFactionId, out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Civil,
                cityId, out absentNote);
            if (advice == null ||
                string.IsNullOrEmpty(targetFactionId)) return advice;
            Officer executor = state.BestSpyOfficer(
                state.PlayerFactionId);
            int intel = executor != null
                ? state.EffectiveIntelligence(executor) : 40;
            int detectChance = GameState.SpyDetectChance(intel, 0, 1);
            // 수동 임무 성공(정보 획득) 예상: 실행 지력과 대상 치안 기반
            CityState targetCity = null;
            if (!string.IsNullOrEmpty(cityId))
                state.Cities.TryGetValue(cityId, out targetCity);
            int security = targetCity != null ? targetCity.Security : 50;
            int successChance = Math.Max(5, Math.Min(95,
                35 + intel / 2 - security / 4));
            int autoChance = (int)SpyDispatch.SuccessPercent(intel);
            advice.Text = state.FactionName(targetFactionId) +
                " 첩자 임무 예상 성공확률 약 " +
                Estimate(state, advice, successChance,
                    "spy_ok_" + targetFactionId) +
                "%, 발각 위험(안전 기준) 약 " +
                Estimate(state, advice, detectChance,
                    "spy_detect_" + targetFactionId) +
                "%입니다. 같은 지력의 자동 첩보 1회 성공확률은 발각 판정 전 약 " +
                Estimate(state, advice, autoChance, "spy_auto") +
                "%입니다.";
            // 잠입 자동 예상: 전체 위험율=(100-지력)%(무력
            // 소폭 보너스, 치안·수도 보정). 지력 90 수도
            // 기준 위험 약 10%, 전부 성공하면 정보 4단계.
            int might = executor != null
                ? state.EffectiveMight(executor) : 50;
            FactionState targetFaction;
            bool capital = targetCity != null &&
                state.Factions.TryGetValue(targetFactionId,
                    out targetFaction) &&
                targetFaction.Def != null &&
                targetFaction.Def.capital_city_id == cityId;
            int danger = (int)Math.Round(GameState
                .AutoInfiltrationDanger01(intel, might,
                    security, capital) * 100);
            bool hasHorse = executor != null &&
                OfficerLife.HasHorse(state, executor.id);
            int capture = (int)Math.Round(GameState
                .AutoInfiltrationCapture01(might,
                    security, capital, hasHorse) * 100);
            int prisoner = (int)Math.Round(
                danger * capture / 100.0);
            advice.Text += " 잠입 자동 위험율 약 " +
                Estimate(state, advice, danger,
                    "spy_inf_danger_" + targetFactionId) +
                "%입니다 (전부 성공하면 정보 4단계). " +
                "발각되면 무력 기준 포로 확률 약 " +
                Estimate(state, advice, capture,
                    "spy_inf_capture_" + targetFactionId) +
                "%, 전체 포로 확률 약 " + prisoner +
                "%입니다. " +
                (hasHorse
                    ? "명마를 소지해 무조건 안 잡히고 도망이 보장되며"
                    : "무력이 높으면 실패해도 도망치기 쉽고") +
                (intel >= 75 && might >= 75
                    ? ", 지력·무력이 모두 높아 안 걸리는 이득과" +
                      " 걸려도 안 잡히는 이득이 중첩됩니다."
                    : intel >= 100
                        ? ", 지력 100이라 아무도 의심하지 않습니다."
                        : ".");
            advice.Text += Predict(state, advice,
                GameState.SpyOutcomeKey(state.TurnCount,
                    targetFactionId), detectChance,
                "첩자가 발각될 것입니다.",
                "첩자가 발각되지 않을 것입니다.");
            return advice;
        }

        /// <summary>첩자 추천 대상: 인접 적 도시 중 치안이 낮고
        /// 가치가 높은 곳을 골라 성공/발각 예상치를 말합니다.</summary>
        public static CounselAdvice SpyTarget(GameState state,
            out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Civil,
                null, out absentNote);
            if (advice == null) return null;
            CityState best = null;
            int bestScore = int.MinValue;
            foreach (CityState mine in
                     state.CitiesOf(state.PlayerFactionId))
            {
                if (mine.Def.connections == null) continue;
                foreach (CityConnection conn in mine.Def.connections)
                {
                    CityState other;
                    if (conn == null ||
                        !state.Cities.TryGetValue(conn.to, out other) ||
                        other.OwnerFactionId == state.PlayerFactionId ||
                        other.OwnerFactionId == "Neutral") continue;
                    int score = other.Def.importance * 20 +
                        other.Troops / 200 - other.Security;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        best = other;
                    }
                }
            }
            if (best == null)
            {
                advice.Text = "인접한 적 도시가 없어 첩자 임무 대상이 없습니다.";
                return advice;
            }
            advice.RecommendedKey = best.Id;
            Officer executor = state.BestSpyOfficer(
                state.PlayerFactionId);
            int intel = executor != null
                ? state.EffectiveIntelligence(executor) : 40;
            int successChance = Math.Max(5, Math.Min(95,
                35 + intel / 2 - best.Security / 4));
            int detectChance = GameState.SpyDetectChance(intel, 0, 1);
            advice.Text = "첩자 추천 대상은 " +
                state.FactionName(best.OwnerFactionId) + "의 " +
                L.Name(best.Def) + "(치안 " + best.Security +
                ")입니다. 예상 성공확률 약 " +
                Estimate(state, advice, successChance,
                    "spy_ok_" + best.OwnerFactionId) +
                "%, 발각 위험 약 " +
                Estimate(state, advice, detectChance,
                    "spy_detect_" + best.OwnerFactionId) + "%입니다.";
            return advice;
        }

        /// <summary>담보 처우(일반 여성): 능력치 기반 추천.
        /// 선택지 키: marry_primary/marry_secondary/servant/release/
        /// ransom/hold/marriage 중 호출 쪽 키와 맞춥니다.</summary>
        public static CounselAdvice Collateral(GameState state,
            string cityId, CommonWomanProfile profile,
            out string absentNote)
        {
            CounselAdvice advice = Pick(state, CounselDomain.Civil,
                cityId, out absentNote);
            if (advice == null) return null;
            int charm = profile != null ? profile.Charm : 40;
            int politics = profile != null ? profile.Politics : 40;
            int house = profile != null ? profile.Housekeeping : 40;
            string rec;
            if (charm >= 65 && politics >= 55) rec = "marry_primary";
            else if (charm >= 55) rec = "marry_secondary";
            else if (house >= 60) rec = "servant";
            else rec = "release";
            if (ShouldErr(advice, state, "collateral"))
                rec = rec == "release" ? "marry_secondary" : "release";
            advice.RecommendedKey = rec;
            string recText = rec == "marry_primary"
                    ? "정실로 맞이하실 만합니다."
                : rec == "marry_secondary"
                    ? "측실로 맞이하시는 게 좋겠습니다."
                : rec == "servant"
                    ? "하녀로 두면 살림에 보탬이 되겠습니다."
                    : "놓아주어 인심을 얻는 게 낫겠습니다.";
            if (advice.Concrete && profile != null)
                advice.Text = "매력 " + charm + ", 정치 " + politics +
                    ", 가사 " + house + "입니다. " + recText;
            else
                advice.Text = recText;
            return advice;
        }
    }
}
