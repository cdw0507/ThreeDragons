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
        public int MonthlyIncome { get { return Def.importance * 120 + Development * 2; } }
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
