using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 역사 이벤트 엔진 (Assets/Data/events.json).
    /// 턴 진행으로 날짜가 이벤트 연/월에 닿으면 조건을 검사해 발생시킵니다.
    /// 플레이어 관련 이벤트는 GameState.PendingEventIds에 넣어 UI 팝업으로
    /// 선택하게 하고, 그 외 이벤트는 자동 적용 후 로그에 남깁니다.
    /// 시나리오 시작 이전 이벤트는 발생하지 않고, 한 번 발생한 이벤트는
    /// 다시 발생하지 않습니다 (발생 기록은 저장 파일에 포함).
    /// </summary>
    public static class EventEngine
    {
        // 시나리오마다 세력 id가 달라서(190년 CaoCao / 220년 Wei 등)
        // 이벤트 데이터의 세력 id를 별칭으로 해소합니다.
        private static readonly Dictionary<string, string[]> Aliases =
            new Dictionary<string, string[]>
            {
                { "Wei", new[] { "Wei", "CaoCao" } },
                { "CaoCao", new[] { "CaoCao", "Wei" } },
                { "Shu", new[] { "Shu", "LiuBei" } },
                { "LiuBei", new[] { "LiuBei", "Shu" } },
                { "Wu", new[] { "Wu", "SunQuan", "SunCe", "SunJian" } },
                { "SunQuan", new[] { "SunQuan", "Wu", "SunCe", "SunJian" } },
                { "SunCe", new[] { "SunCe", "SunQuan", "Wu", "SunJian" } },
                { "SunJian", new[] { "SunJian", "SunCe", "SunQuan", "Wu" } },
            };

        /// <summary>이벤트 데이터의 세력 id를 현재 시나리오의 세력 id로 바꿉니다. 없으면 null.</summary>
        public static string ResolveFactionId(GameState state, string id)
        {
            if (state == null || string.IsNullOrEmpty(id)) return null;
            if (id == "player") return state.PlayerFactionId;
            if (state.Factions.ContainsKey(id)) return id;
            string[] candidates;
            if (Aliases.TryGetValue(id, out candidates))
                foreach (string c in candidates)
                    if (state.Factions.ContainsKey(c)) return c;
            return null;
        }

        public static HistoricalEvent Find(GameState state, string eventId)
        {
            if (state == null || state.Data == null || state.Data.Events == null)
                return null;
            foreach (HistoricalEvent e in state.Data.Events)
                if (e != null && e.id == eventId) return e;
            return null;
        }

        public static string Title(HistoricalEvent e)
        {
            if (e == null) return "";
            return L.IsEnglish && !string.IsNullOrEmpty(e.title_en)
                ? e.title_en : e.title_ko;
        }

        public static string Description(HistoricalEvent e)
        {
            if (e == null) return "";
            return L.IsEnglish && !string.IsNullOrEmpty(e.description_en)
                ? e.description_en : e.description_ko;
        }

        public static string ChoiceLabel(EventChoice c)
        {
            if (c == null) return "";
            return L.IsEnglish && !string.IsNullOrEmpty(c.label_en)
                ? c.label_en : c.label_ko;
        }

        private static int DateValue(int year, int month)
        {
            return year * 12 + month;
        }

        private static bool ConditionsMet(GameState state, HistoricalEvent e)
        {
            if (e.required_faction_ids != null)
                foreach (string fid in e.required_faction_ids)
                {
                    string resolved = ResolveFactionId(state, fid);
                    FactionState f;
                    if (resolved == null ||
                        !state.Factions.TryGetValue(resolved, out f) || !f.Alive)
                        return false;
                }
            if (e.required_officer_ids != null)
                foreach (string oid in e.required_officer_ids)
                    if (state.DeadOfficers.Contains(oid)) return false;
            return true;
        }

        const string Coalition="anti_dong_zhuo_coalition";

        public static bool CanChoose(GameState s,HistoricalEvent e)
        {
            if(e.choices==null || e.choices.Count==0)return false;
            if(e.id!=Coalition)return true;
            return s.PlayerFactionId!="DongZhuo" && InvolvesPlayer(s,e) &&
                (!s.IsOfficerMode || s.PlayerFaction.RulerOfficerId==s.PlayerOfficerId);
        }

        static string CoalitionResult(GameState s,HistoricalEvent e,int index)
        {
            // The target is involved in the news but is never a signatory.
            var members=new List<string>();
            bool decide=CanChoose(s,e) && index>=0 && index<e.choices.Count;
            foreach(string id in e.related_faction_ids){
                if(id=="DongZhuo" || !s.Factions.TryGetValue(id,out var faction) || !faction.Alive)continue;
                bool join=decide && id==s.PlayerFactionId ? index==0 : id=="YuanShao" || id=="CaoCao";
                if(!join)continue;
                string key=GameState.PairKey(id,"DongZhuo");
                s.Alliances.Remove(key);
                s.MarriageAlliances.Remove(key);
                s.ClearAlliancePeriod(key);
                s.AddRelation(id,"DongZhuo",-s.GetRelation(id,"DongZhuo"));
                foreach(string ally in members)s.RegisterAlliance(id,ally);
                members.Add(id);
            }
            string result=L.F("log_event",Title(e));
            if(decide){
                var choice=e.choices[index];
                ApplyEffects(s,choice.effects,s.PlayerFactionId);
                result+=" "+(L.IsEnglish?choice.result_en:choice.result_ko);
            }
            if(members.Count>0)result+=" · "+string.Join(", ",members.ConvertAll(id=>s.FactionName(id)));
            s.AddLog(result);
            return result;
        }

        private static bool InvolvesPlayer(GameState state, HistoricalEvent e)
        {
            if (e.related_faction_ids == null) return false;
            foreach (string fid in e.related_faction_ids)
                if (ResolveFactionId(state, fid) == state.PlayerFactionId)
                    return true;
            return false;
        }

        /// <summary>
        /// 현재 날짜까지 닿은 이벤트를 검사합니다. 게임 시작 시와 턴 종료
        /// (날짜 진행 후)에 호출합니다. 조건을 못 채운 이벤트도 발생 처리해
        /// 지나간 역사로 남깁니다(뒤늦게 터지지 않음).
        /// </summary>
        public static void Check(GameState state, Random rng)
        {
            if (rng == null) rng = new Random();
            if (state == null || state.Data == null || state.Data.Events == null ||
                state.Scenario == null) return;
            int startMonth = state.Scenario.start_month > 0
                ? state.Scenario.start_month : 1;
            int start = DateValue(state.Scenario.year, startMonth);
            int now = DateValue(state.Year, state.Month);

            foreach (HistoricalEvent e in state.Data.Events)
            {
                if (e == null || string.IsNullOrEmpty(e.id)) continue;
                if (state.FiredEvents.Contains(e.id)) continue;
                int when = DateValue(e.year, e.month > 0 ? e.month : 1);
                if (when < start || when > now) continue;
                state.FiredEvents.Add(e.id);
                if (!ConditionsMet(state, e)) continue;

                if (InvolvesPlayer(state, e))
                {
                    // 플레이어 관련: 팝업으로 보여주고 선택 후 적용
                    if (!state.PendingEventIds.Contains(e.id))
                        state.PendingEventIds.Add(e.id);
                }
                else
                {
                    Apply(state, e, -1, rng);
                }
            }
        }

        /// <summary>
        /// 이벤트 효과를 적용합니다. choiceIndex가 0 이상이면 해당 선택지
        /// 효과까지 적용합니다. 자동 적용(-1)인데 선택지가 있으면 AI가
        /// 무작위로 하나를 고른 것으로 처리합니다.
        /// </summary>
        public static string Apply(GameState state, HistoricalEvent e,
            int choiceIndex, Random rng)
        {
            if (rng == null) rng = new Random();
            if (state == null || e == null) return null;
            state.PendingEventIds.Remove(e.id);
            if(e.id==Coalition)return CoalitionResult(state,e,choiceIndex);
            string actor = PrimaryFaction(state, e);
            ApplyEffects(state, e.effects, actor);

            string resultText = null;
            if (e.choices != null && e.choices.Count > 0)
            {
                int idx = choiceIndex;
                if (idx < 0 || idx >= e.choices.Count)
                    idx = rng.Next(e.choices.Count); // AI 자동 선택
                EventChoice choice = e.choices[idx];
                ApplyEffects(state, choice.effects, actor);
                resultText = L.IsEnglish &&
                             !string.IsNullOrEmpty(choice.result_en)
                    ? choice.result_en : choice.result_ko;
            }

            string msg = L.F("log_event", Title(e)) +
                (string.IsNullOrEmpty(resultText) ? "" : " " + resultText);
            state.AddLog(msg);
            state.UpdateFactionAlive();
            state.CheckGameEnd();
            return msg;
        }

        /// <summary>선택지 효과의 "player"가 가리킬 세력: 플레이어 관련이면 플레이어, 아니면 첫 관련 세력.</summary>
        private static string PrimaryFaction(GameState state, HistoricalEvent e)
        {
            if (InvolvesPlayer(state, e)) return state.PlayerFactionId;
            if (e.related_faction_ids != null)
                foreach (string fid in e.related_faction_ids)
                {
                    string resolved = ResolveFactionId(state, fid);
                    FactionState f;
                    if (resolved != null &&
                        state.Factions.TryGetValue(resolved, out f) && f.Alive)
                        return resolved;
                }
            return state.PlayerFactionId;
        }

        private static string ResolveActor(GameState state, string id, string actor)
        {
            if (id == "player") return actor;
            return ResolveFactionId(state, id);
        }

        private static void ApplyEffects(GameState state,
            List<EventEffect> effects, string actor)
        {
            if (effects == null) return;
            foreach (EventEffect ef in effects)
            {
                if (ef == null) continue;
                string fid = ResolveActor(state, ef.faction_id, actor);
                FactionState faction = null;
                if (fid != null) state.Factions.TryGetValue(fid, out faction);

                switch (ef.type)
                {
                    case "gold":
                        if (faction != null && faction.Alive)
                            faction.Gold = Math.Max(0, faction.Gold + ef.amount);
                        break;
                    case "troops":
                    {
                        CityState cs = TargetCity(state, ef, fid);
                        if (cs != null)
                            cs.Troops = Math.Max(0, cs.Troops + ef.amount);
                        break;
                    }
                    case "morale":
                    case "development":
                        foreach (CityState cs in TargetCities(state, ef, fid))
                        {
                            if (ef.type == "morale")
                                cs.Morale = Clamp(cs.Morale + ef.amount);
                            else
                                cs.Development = Clamp(cs.Development + ef.amount);
                        }
                        break;
                    case "loyalty":
                        if (!string.IsNullOrEmpty(ef.officer_id))
                        {
                            state.AddLoyalty(ef.officer_id, ef.amount);
                        }
                        else if (fid != null)
                        {
                            List<string> ids = new List<string>();
                            foreach (KeyValuePair<string, string> kv in
                                     state.OfficerFaction)
                                if (kv.Value == fid) ids.Add(kv.Key);
                            foreach (string id in ids)
                                state.AddLoyalty(id, ef.amount);
                        }
                        break;
                    case "relation":
                    {
                        string target = ResolveActor(state,
                            ef.target_faction_id, actor);
                        if (fid != null && target != null)
                            state.AddRelation(fid, target, ef.amount);
                        break;
                    }
                    case "alliance":
                    {
                        string target = ResolveActor(state,
                            ef.target_faction_id, actor);
                        FactionState tf;
                        if (faction != null && faction.Alive && target != null &&
                            state.Factions.TryGetValue(target, out tf) && tf.Alive)
                        {
                            state.RegisterAlliance(fid, target);
                            string pair = GameState.PairKey(fid, target);
                            state.WarUntilTurn.Remove(pair);
                        }
                        break;
                    }
                    case "seal":
                        if (faction != null)
                            faction.HasImperialSeal = true;
                        break;
                    case "abdication":
                        if (faction != null)
                            faction.AbdicationGranted = true;
                        break;
                    case "title_king":
                        if (faction != null && fid != null)
                        {
                            if (!state.CanClaimKing(fid) &&
                                faction.TitleRank < 1)
                                faction.TitleRank = 1;
                            else state.ClaimKing(fid);
                        }
                        break;
                    case "title_emperor":
                        if (faction != null && fid != null)
                        {
                            if (!state.CanClaimEmperor(fid) &&
                                faction.TitleRank < 2)
                                faction.TitleRank = 2;
                            else state.ClaimEmperor(fid);
                        }
                        break;
                    case "marriage_alliance":
                    {
                        string target = ResolveActor(state,
                            ef.target_faction_id, actor);
                        if (fid != null && target != null)
                        {
                            state.RegisterAlliance(fid, target, true);
                            string pair = GameState.PairKey(fid, target);
                            state.WarUntilTurn.Remove(pair);
                            state.AddRelation(fid, target, 25);
                        }
                        break;
                    }
                    case "join_officer":
                    {
                        // 재야 장수만 합류. 이미 같은 세력이면 충성도 상승,
                        // 다른 세력 소속이거나 사망/포로면 건너뜁니다.
                        string oid = ef.officer_id;
                        if (faction == null || !faction.Alive ||
                            string.IsNullOrEmpty(oid) ||
                            state.DeadOfficers.Contains(oid) ||
                            state.PrisonerOf.ContainsKey(oid)) break;
                        string current;
                        if (state.OfficerFaction.TryGetValue(oid, out current))
                        {
                            if (current == fid) state.AddLoyalty(oid, 10);
                            break;
                        }
                        state.JoinFaction(oid, fid, 80);
                        Officer o;
                        if (state.Data.OfficerById.TryGetValue(oid, out o))
                            state.AddLog(L.F("log_event_join", L.Name(o),
                                state.FactionName(fid)));
                        break;
                    }
                }
            }
        }

        private static int Clamp(int v)
        {
            return Math.Max(0, Math.Min(100, v));
        }

        /// <summary>병력 효과 대상 도시: city_id 지정, 없으면 세력 수도/최대 도시.</summary>
        private static CityState TargetCity(GameState state, EventEffect ef,
            string fid)
        {
            CityState cs;
            if (!string.IsNullOrEmpty(ef.city_id) &&
                state.Cities.TryGetValue(ef.city_id, out cs))
                return cs;
            if (fid == null) return null;
            List<CityState> mine = state.CitiesOf(fid);
            return mine.Count > 0 ? mine[0] : null;
        }

        /// <summary>민심/개발도 효과 대상: city_id 지정, 없으면 세력 전 도시.</summary>
        private static List<CityState> TargetCities(GameState state,
            EventEffect ef, string fid)
        {
            List<CityState> result = new List<CityState>();
            CityState cs;
            if (!string.IsNullOrEmpty(ef.city_id))
            {
                if (state.Cities.TryGetValue(ef.city_id, out cs))
                    result.Add(cs);
                return result;
            }
            if (fid != null) result.AddRange(state.CitiesOf(fid));
            return result;
        }
    }
}
