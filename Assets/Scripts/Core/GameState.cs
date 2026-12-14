using System;
using System.Collections.Generic;
using ThreeDragons.Data;
using UnityEngine;

namespace ThreeDragons.Core
{
    public class FactionState
    {
        public ScenarioFaction Def;
        public int Gold;
        public bool IsPlayer;
        public bool Alive = true;
        public string Id { get { return Def.id; } }
    }

    public class CityState
    {
        public City Def;
        public string OwnerFactionId;
        public int Troops;
        public int Development; // 0~100, 수입과 병력 상한에 영향
        public string Id { get { return Def.id; } }
        public int TroopCap { get { return Def.importance * 3000 + Development * 30; } }
        public int MonthlyIncome { get { return Def.importance * 80 + Development; } }
        // 병력 유지비: 병력 1,000당 월 25자금 (자금 무한 누적 방지, tools/simulate.py와 동일 수치)
        public int MonthlyUpkeep { get { return Troops * 25 / 1000; } }
    }

    /// <summary>
    /// 한 판의 게임 상태. 시나리오 데이터로 초기화하고,
    /// 턴 진행/이동/공격은 TurnEngine과 이 클래스의 메서드로 처리합니다.
    /// Unity 오브젝트에 의존하지 않아 규칙만 따로 테스트할 수 있습니다.
    /// </summary>
    public class GameState
    {
        public GameData Data;
        public Scenario Scenario;
        public int Year;
        public int Month;
        public string PlayerFactionId;

        public Dictionary<string, FactionState> Factions =
            new Dictionary<string, FactionState>();
        public Dictionary<string, CityState> Cities =
            new Dictionary<string, CityState>();
        // 장수 id -> 소속 세력 id / 배치 도시 id
        public Dictionary<string, string> OfficerFaction =
            new Dictionary<string, string>();
        public Dictionary<string, string> OfficerCity =
            new Dictionary<string, string>();
        public List<string> Log = new List<string>();
        public int TurnCount;
        public bool GameOver;
        public bool PlayerWon;
        public string ResultText = "";
        // 외교: "세력A|세력B"(사전순) -> 우호도 -100~100, 동맹 쌍 집합
        public Dictionary<string, int> Relations = new Dictionary<string, int>();
        public HashSet<string> Alliances = new HashSet<string>();

        public FactionState PlayerFaction
        {
            get
            {
                FactionState f;
                return Factions.TryGetValue(PlayerFactionId, out f) ? f : null;
            }
        }

        public static GameState Create(GameData data, Scenario scenario, string playerFactionId)
        {
            GameState s = new GameState
            {
                Data = data,
                Scenario = scenario,
                Year = scenario.year,
                Month = scenario.start_month > 0 ? scenario.start_month : 1,
                PlayerFactionId = playerFactionId,
            };

            foreach (ScenarioFaction def in scenario.factions)
            {
                s.Factions[def.id] = new FactionState
                {
                    Def = def,
                    Gold = 1000,
                    IsPlayer = def.id == playerFactionId,
                };
            }

            Dictionary<string, string> ownerByCity = new Dictionary<string, string>();
            if (scenario.city_owners != null)
                foreach (ScenarioCityOwner o in scenario.city_owners)
                    ownerByCity[o.city_id] = o.faction_id;

            foreach (City c in data.Cities)
            {
                string owner;
                if (!ownerByCity.TryGetValue(c.id, out owner) ||
                    !s.Factions.ContainsKey(owner))
                    owner = "Neutral";
                CityState cs = new CityState
                {
                    Def = c,
                    OwnerFactionId = owner,
                    Development = 30 + c.importance * 8,
                };
                cs.Troops = cs.TroopCap * 6 / 10;
                s.Cities[c.id] = cs;
            }

            s.AssignOfficers();
            s.AddLog(scenario.year + "년 " + scenario.name_ko + " 시나리오 시작");
            return s;
        }

        private void AssignOfficers()
        {
            // officers.json faction -> 시나리오 세력 매핑
            Dictionary<string, string> sourceToFaction = new Dictionary<string, string>();
            foreach (ScenarioFaction def in Scenario.factions)
            {
                if (def.officer_source_factions == null) continue;
                foreach (string src in def.officer_source_factions)
                    sourceToFaction[src] = def.id;
            }

            Dictionary<string, ScenarioOfficerOverride> overrides =
                new Dictionary<string, ScenarioOfficerOverride>();
            if (Scenario.officer_overrides != null)
                foreach (ScenarioOfficerOverride o in Scenario.officer_overrides)
                    overrides[o.officer_id] = o;

            // 세력별 도시 목록 (중요도 높은 순) - 장수 분산 배치용
            Dictionary<string, List<CityState>> citiesByFaction =
                new Dictionary<string, List<CityState>>();
            foreach (CityState cs in Cities.Values)
            {
                List<CityState> list;
                if (!citiesByFaction.TryGetValue(cs.OwnerFactionId, out list))
                    citiesByFaction[cs.OwnerFactionId] = list = new List<CityState>();
                list.Add(cs);
            }
            foreach (List<CityState> list in citiesByFaction.Values)
                list.Sort((a, b) => b.Def.importance.CompareTo(a.Def.importance));

            Dictionary<string, int> roundRobin = new Dictionary<string, int>();

            // 세력 규모에 비해 장수가 과다해지지 않도록, 능력치 상위 장수만 등장시킵니다.
            // (생몰년 미상 장수가 많아 생존 필터만으로는 부족합니다. 군주/override는 항상 포함)
            Dictionary<string, List<Officer>> candidates =
                new Dictionary<string, List<Officer>>();
            foreach (Officer o in Data.Officers)
            {
                if (!IsAliveIn(o, Year)) continue;
                string fid;
                ScenarioOfficerOverride ov0;
                if (overrides.TryGetValue(o.id, out ov0)) fid = ov0.faction_id;
                else if (!sourceToFaction.TryGetValue(o.faction ?? "", out fid)) continue;
                List<Officer> list;
                if (!candidates.TryGetValue(fid, out list))
                    candidates[fid] = list = new List<Officer>();
                list.Add(o);
            }
            HashSet<string> included = new HashSet<string>();
            foreach (KeyValuePair<string, List<Officer>> kv in candidates)
            {
                List<CityState> owned;
                int cityCount = citiesByFaction.TryGetValue(kv.Key, out owned)
                    ? owned.Count : 0;
                int limit = 10 + cityCount * 10;
                kv.Value.Sort((a, b) => BattlePower(b).CompareTo(BattlePower(a)));
                string rulerId = Factions.TryGetValue(kv.Key, out FactionState fs)
                    ? fs.Def.ruler_officer_id : null;
                int taken = 0;
                foreach (Officer o in kv.Value)
                {
                    bool forced = o.id == rulerId || overrides.ContainsKey(o.id);
                    if (!forced && taken >= limit) continue;
                    included.Add(o.id);
                    taken++;
                }
            }

            foreach (Officer o in Data.Officers)
            {
                if (!included.Contains(o.id)) continue;

                string factionId;
                string cityId = null;
                ScenarioOfficerOverride ov;
                if (overrides.TryGetValue(o.id, out ov))
                {
                    factionId = ov.faction_id;
                    cityId = ov.city_id;
                }
                else if (!sourceToFaction.TryGetValue(o.faction ?? "", out factionId))
                {
                    continue; // 이 시나리오에 등장하지 않는 세력의 장수
                }
                if (!Factions.ContainsKey(factionId)) continue;

                if (string.IsNullOrEmpty(cityId) || !Cities.ContainsKey(cityId))
                {
                    ScenarioFaction def = Factions[factionId].Def;
                    if (o.id == def.ruler_officer_id &&
                        !string.IsNullOrEmpty(def.capital_city_id))
                    {
                        cityId = def.capital_city_id;
                    }
                    else
                    {
                        List<CityState> owned;
                        if (!citiesByFaction.TryGetValue(factionId, out owned) ||
                            owned.Count == 0)
                            continue; // 도시 없는 세력 장수는 등장시키지 않음
                        int idx;
                        roundRobin.TryGetValue(factionId, out idx);
                        // 상위 도시 위주로 분산 (중요도 4 이상 도시 우선 순환)
                        int pool = Math.Min(owned.Count, 6);
                        cityId = owned[idx % pool].Id;
                        roundRobin[factionId] = idx + 1;
                    }
                }

                OfficerFaction[o.id] = factionId;
                OfficerCity[o.id] = cityId;
            }
        }

        public static bool IsAliveIn(Officer o, int year)
        {
            if (o.birth > 0 && o.birth > year - 15) return false; // 15세 미만 제외
            if (o.death > 0 && o.death < year) return false;
            return true;
        }

        // ---------- 조회 ----------

        public List<CityState> CitiesOf(string factionId)
        {
            List<CityState> result = new List<CityState>();
            foreach (CityState cs in Cities.Values)
                if (cs.OwnerFactionId == factionId) result.Add(cs);
            result.Sort((a, b) => b.Def.importance.CompareTo(a.Def.importance));
            return result;
        }

        public List<Officer> OfficersIn(string cityId)
        {
            List<Officer> result = new List<Officer>();
            foreach (KeyValuePair<string, string> kv in OfficerCity)
            {
                if (kv.Value != cityId) continue;
                Officer o;
                if (Data.OfficerById.TryGetValue(kv.Key, out o)) result.Add(o);
            }
            result.Sort((a, b) => BattlePower(b).CompareTo(BattlePower(a)));
            return result;
        }

        public int OfficerCountOf(string factionId)
        {
            int n = 0;
            foreach (string f in OfficerFaction.Values)
                if (f == factionId) n++;
            return n;
        }

        public int TotalTroopsOf(string factionId)
        {
            int n = 0;
            foreach (CityState cs in Cities.Values)
                if (cs.OwnerFactionId == factionId) n += cs.Troops;
            return n;
        }

        public static int BattlePower(Officer o)
        {
            if (o == null || o.stats == null) return 50;
            return o.stats.leadership * 2 + o.stats.might + o.stats.intelligence / 2;
        }

        public Officer BestOfficerIn(string cityId, string factionId)
        {
            Officer best = null;
            foreach (Officer o in OfficersIn(cityId))
            {
                string f;
                if (!OfficerFaction.TryGetValue(o.id, out f) || f != factionId) continue;
                if (best == null || BattlePower(o) > BattlePower(best)) best = o;
            }
            return best;
        }

        public bool AreAdjacent(string a, string b)
        {
            City ca;
            if (!Data.CityById.TryGetValue(a, out ca) || ca.connections == null)
                return false;
            foreach (CityConnection conn in ca.connections)
                if (conn.to == b) return true;
            return false;
        }

        public Color FactionColor(string factionId)
        {
            FactionState f;
            Color c;
            if (Factions.TryGetValue(factionId, out f) &&
                ColorUtility.TryParseHtmlString(f.Def.color, out c))
                return c;
            return Color.gray;
        }

        public string FactionName(string factionId)
        {
            FactionState f;
            return Factions.TryGetValue(factionId, out f) ? f.Def.name_ko : factionId;
        }

        public void AddLog(string message)
        {
            Log.Add(Year + "년 " + Month + "월: " + message);
            if (Log.Count > 200) Log.RemoveAt(0);
            Debug.Log("[ThreeDragons] " + message);
        }

        // ---------- 이동 / 공격 ----------

        /// <summary>
        /// 인접 도시로 부대 이동. 아군 도시면 병력 합류, 적/중립 도시면 전투.
        /// 결과 설명 문자열을 반환하고, 불가능하면 null을 반환합니다.
        /// </summary>
        public string OrderMove(string factionId, string fromCityId, string toCityId,
            int troops, System.Random rng)
        {
            CityState from, to;
            if (!Cities.TryGetValue(fromCityId, out from) ||
                !Cities.TryGetValue(toCityId, out to))
                return null;
            if (from.OwnerFactionId != factionId) return null;
            if (!AreAdjacent(fromCityId, toCityId)) return null;
            troops = Math.Min(troops, from.Troops);
            if (troops <= 0) return null;

            Officer attacker = BestOfficerIn(fromCityId, factionId);
            from.Troops -= troops;

            if (to.OwnerFactionId == factionId)
            {
                to.Troops += troops;
                if (attacker != null) OfficerCity[attacker.id] = toCityId;
                string msg = FactionName(factionId) + " 부대가 " + from.Def.name_ko +
                             "에서 " + to.Def.name_ko + "로 이동 (병력 " + troops + ")";
                AddLog(msg);
                return msg;
            }

            string defenderFaction = to.OwnerFactionId;
            if (AreAllied(factionId, defenderFaction))
            {
                string blocked = FactionName(defenderFaction) + "와(과)는 동맹 중이라 공격할 수 없습니다.";
                AddLog(blocked);
                from.Troops += troops;
                return blocked;
            }
            if (defenderFaction != "Neutral")
                AddRelation(factionId, defenderFaction, -20);
            Officer defender = BestOfficerIn(toCityId, defenderFaction);
            BattleResult r = BattleResolver.Resolve(
                attacker, troops, defender, to.Troops, rng);

            string result;
            if (r.AttackerWon)
            {
                to.OwnerFactionId = factionId;
                to.Troops = r.AttackerRemaining;
                to.Development = Math.Max(10, to.Development - 10);
                if (attacker != null) OfficerCity[attacker.id] = toCityId;
                // 패한 쪽 장수들은 인접 아군 도시로 후퇴, 없으면 재야(배치 해제)
                RetreatOfficers(toCityId, defenderFaction);
                result = FactionName(factionId) + "이(가) " + to.Def.name_ko +
                         " 점령! (공격 잔존 " + r.AttackerRemaining +
                         ", 수비 손실 " + r.DefenderLosses + ")";
            }
            else
            {
                to.Troops = r.DefenderRemaining;
                from.Troops += r.AttackerRemaining; // 잔존 병력 귀환
                result = FactionName(factionId) + "의 " + to.Def.name_ko +
                         " 공격 실패 (공격 손실 " + r.AttackerLosses +
                         ", 수비 잔존 " + r.DefenderRemaining + ")";
            }
            AddLog(result);
            UpdateFactionAlive();
            CheckGameEnd();
            return result;
        }

        private void RetreatOfficers(string cityId, string factionId)
        {
            City city = Data.CityById[cityId];
            string retreatTo = null;
            if (city.connections != null)
            {
                foreach (CityConnection conn in city.connections)
                {
                    CityState cs;
                    if (Cities.TryGetValue(conn.to, out cs) &&
                        cs.OwnerFactionId == factionId)
                    {
                        retreatTo = conn.to;
                        break;
                    }
                }
            }
            List<string> ids = new List<string>();
            foreach (KeyValuePair<string, string> kv in OfficerCity)
            {
                string f;
                if (kv.Value == cityId &&
                    OfficerFaction.TryGetValue(kv.Key, out f) && f == factionId)
                    ids.Add(kv.Key);
            }
            foreach (string id in ids)
            {
                if (retreatTo != null) OfficerCity[id] = retreatTo;
                else { OfficerCity.Remove(id); OfficerFaction.Remove(id); }
            }
        }


        // ---------- 승리 / 패배 ----------

        public const float VictoryCityRatio = 0.8f;

        /// <summary>승패가 결정됐으면 GameOver를 세우고 true 반환.</summary>
        public bool CheckGameEnd()
        {
            if (GameOver) return true;
            int total = Cities.Count;
            int mine = CitiesOf(PlayerFactionId).Count;
            if (mine == 0)
            {
                GameOver = true; PlayerWon = false;
                ResultText = FactionName(PlayerFactionId) + " 세력이 멸망했습니다.";
                AddLog(ResultText);
                return true;
            }
            if (mine >= total * VictoryCityRatio)
            {
                GameOver = true; PlayerWon = true;
                ResultText = mine >= total
                    ? "천하를 통일했습니다!"
                    : "천하의 " + (int)(VictoryCityRatio * 100) + "% 이상을 차지해 승리했습니다!";
                AddLog(ResultText);
                return true;
            }
            foreach (FactionState f in Factions.Values)
            {
                if (f.Id == PlayerFactionId || f.Id == "Neutral" || !f.Alive) continue;
                if (CitiesOf(f.Id).Count >= total * VictoryCityRatio)
                {
                    GameOver = true; PlayerWon = false;
                    ResultText = f.Def.name_ko + " 세력이 천하를 장악했습니다.";
                    AddLog(ResultText);
                    return true;
                }
            }
            return false;
        }

        public string ElapsedText()
        {
            int months = TurnCount;
            return (months / 12) + "년 " + (months % 12) + "개월";
        }

        // ---------- 외교 ----------

        public static string PairKey(string a, string b)
        {
            return string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;
        }

        public int GetRelation(string a, string b)
        {
            int v;
            return Relations.TryGetValue(PairKey(a, b), out v) ? v : 0;
        }

        public void AddRelation(string a, string b, int delta)
        {
            if (a == b || a == "Neutral" || b == "Neutral") return;
            string key = PairKey(a, b);
            int v = Math.Max(-100, Math.Min(100, GetRelation(a, b) + delta));
            Relations[key] = v;
        }

        public string RelationLabel(string a, string b)
        {
            if (AreAllied(a, b)) return "동맹";
            int v = GetRelation(a, b);
            if (v >= 40) return "우호";
            if (v <= -40) return "적대";
            return "중립";
        }

        public bool AreAllied(string a, string b)
        {
            if (a == b) return false;
            return Alliances.Contains(PairKey(a, b));
        }

        public const int GiftCost = 500;

        /// <summary>자금 선물로 우호도 +15. 성공하면 설명 반환, 아니면 null.</summary>
        public string SendGift(string fromId, string toId)
        {
            FactionState from, to;
            if (!Factions.TryGetValue(fromId, out from) ||
                !Factions.TryGetValue(toId, out to) || !to.Alive) return null;
            if (from.Gold < GiftCost) return null;
            from.Gold -= GiftCost;
            AddRelation(fromId, toId, 15);
            string msg = FactionName(fromId) + "이(가) " + FactionName(toId) +
                         "에 선물을 보내 우호도가 올랐습니다. (현재 " +
                         GetRelation(fromId, toId) + ")";
            AddLog(msg);
            return msg;
        }

        /// <summary>동맹 제안. 우호도 40 이상 필요, 상대가 약할수록 수락 확률 상승.</summary>
        public string ProposeAlliance(string fromId, string toId, System.Random rng)
        {
            if (AreAllied(fromId, toId)) return null;
            FactionState to;
            if (!Factions.TryGetValue(toId, out to) || !to.Alive) return null;
            int relation = GetRelation(fromId, toId);
            if (relation < 40)
            {
                string msg = FactionName(toId) + "이(가) 동맹 제안을 거절했습니다. (우호도 부족)";
                AddLog(msg);
                return msg;
            }
            int myCities = CitiesOf(fromId).Count;
            int theirCities = CitiesOf(toId).Count;
            int chance = 30 + relation / 2 + (myCities - theirCities) * 2;
            chance = Math.Max(10, Math.Min(95, chance));
            if (rng.Next(100) < chance)
            {
                Alliances.Add(PairKey(fromId, toId));
                string msg = FactionName(fromId) + "와(과) " + FactionName(toId) +
                             "이(가) 동맹을 맺었습니다!";
                AddLog(msg);
                return msg;
            }
            AddRelation(fromId, toId, -5);
            string rejected = FactionName(toId) + "이(가) 동맹 제안을 거절했습니다.";
            AddLog(rejected);
            return rejected;
        }

        public string BreakAlliance(string fromId, string toId)
        {
            if (!Alliances.Remove(PairKey(fromId, toId))) return null;
            AddRelation(fromId, toId, -30);
            string msg = FactionName(fromId) + "이(가) " + FactionName(toId) +
                         "와(과)의 동맹을 파기했습니다.";
            AddLog(msg);
            return msg;
        }

        // ---------- 등용 ----------

        /// <summary>현재 연도에 살아 있고 어느 세력에도 속하지 않은 재야 장수.</summary>
        public List<Officer> FreeOfficers()
        {
            List<Officer> result = new List<Officer>();
            foreach (Officer o in Data.Officers)
            {
                if (OfficerFaction.ContainsKey(o.id)) continue;
                if (!IsAliveIn(o, Year)) continue;
                result.Add(o);
            }
            result.Sort((a, b) => TotalStats(b).CompareTo(TotalStats(a)));
            return result;
        }

        public static int TotalStats(Officer o)
        {
            if (o == null || o.stats == null) return 0;
            return o.stats.leadership + o.stats.might + o.stats.intelligence +
                   o.stats.politics + o.stats.charm;
        }

        public static int MaxStat(Officer o)
        {
            if (o == null || o.stats == null) return 50;
            int m = o.stats.leadership;
            m = Math.Max(m, o.stats.might);
            m = Math.Max(m, o.stats.intelligence);
            m = Math.Max(m, o.stats.politics);
            return Math.Max(m, o.stats.charm);
        }

        public int RecruitCost(Officer o)
        {
            return 200 + MaxStat(o) * 5;
        }

        /// <summary>등용 성공 확률(%). 군주 매력이 높고 장수가 평범할수록, 자금을 쓸수록 상승.</summary>
        public int RecruitChance(string factionId, Officer o, int goldSpend)
        {
            int rulerCharm = 50;
            FactionState f;
            Officer ruler;
            if (Factions.TryGetValue(factionId, out f) &&
                !string.IsNullOrEmpty(f.Def.ruler_officer_id) &&
                Data.OfficerById.TryGetValue(f.Def.ruler_officer_id, out ruler) &&
                ruler.stats != null)
                rulerCharm = ruler.stats.charm;
            int chance = 25 + rulerCharm / 2 - MaxStat(o) / 3 + goldSpend / 50;
            return Math.Max(5, Math.Min(90, chance));
        }

        /// <summary>재야 장수 등용 시도. 비용을 지출하고 성공 시 수도(없으면 최대 도시)에 배치.</summary>
        public string TryRecruit(string factionId, string officerId, System.Random rng)
        {
            FactionState f;
            Officer o;
            if (!Factions.TryGetValue(factionId, out f) || !f.Alive) return null;
            if (!Data.OfficerById.TryGetValue(officerId, out o)) return null;
            if (OfficerFaction.ContainsKey(officerId)) return null;
            int cost = RecruitCost(o);
            if (f.Gold < cost) return null;
            f.Gold -= cost;
            if (rng.Next(100) < RecruitChance(factionId, o, cost))
            {
                string cityId = f.Def.capital_city_id;
                CityState cap;
                if (string.IsNullOrEmpty(cityId) ||
                    !Cities.TryGetValue(cityId, out cap) ||
                    cap.OwnerFactionId != factionId)
                {
                    List<CityState> mine = CitiesOf(factionId);
                    if (mine.Count == 0) return null;
                    cityId = mine[0].Id;
                }
                OfficerFaction[officerId] = factionId;
                OfficerCity[officerId] = cityId;
                string msg = o.name_ko + "이(가) " + FactionName(factionId) +
                             "에 등용되었습니다! (" + Cities[cityId].Def.name_ko + " 배치)";
                AddLog(msg);
                return msg;
            }
            string fail = o.name_ko + " 등용에 실패했습니다. (자금 " + cost + " 지출)";
            AddLog(fail);
            return fail;
        }

        public void UpdateFactionAlive()
        {
            foreach (FactionState f in Factions.Values)
            {
                if (f.Id == "Neutral") continue;
                bool wasAlive = f.Alive;
                f.Alive = CitiesOf(f.Id).Count > 0;
                if (wasAlive && !f.Alive)
                    AddLog(f.Def.name_ko + " 세력이 멸망했습니다.");
            }
        }
    }
}
