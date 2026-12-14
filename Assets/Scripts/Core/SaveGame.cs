using System;
using System.Collections.Generic;
using System.IO;
using ThreeDragons.Data;
using UnityEngine;

namespace ThreeDragons.Core
{
    // 저장 파일 DTO. JsonUtility로 직렬화하므로 Dictionary 대신 리스트를 씁니다.

    [Serializable]
    public class SaveFaction { public string id; public int gold; public bool alive; }

    [Serializable]
    public class SaveCity
    {
        public string id; public string owner; public int troops; public int development;
    }

    [Serializable]
    public class SaveOfficer { public string id; public string faction; public string city; }

    [Serializable]
    public class SaveRelation { public string pair; public int value; }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string saved_at;        // 표시용 저장 시각
        public string scenario_id;
        public string scenario_name;
        public string player_faction_id;
        public string player_faction_name;
        public int year;
        public int month;
        public int turn_count;
        public List<SaveFaction> factions = new List<SaveFaction>();
        public List<SaveCity> cities = new List<SaveCity>();
        public List<SaveOfficer> officers = new List<SaveOfficer>();
        public List<SaveRelation> relations = new List<SaveRelation>();
        public List<string> alliances = new List<string>();
        public List<string> log = new List<string>();
    }

    /// <summary>
    /// 슬롯 3개 저장/불러오기. 파일은 Application.persistentDataPath 아래
    /// threedragons_save_{슬롯}.json 으로 저장됩니다.
    /// </summary>
    public static class SaveGame
    {
        public const int SlotCount = 3;

        private static string PathFor(int slot)
        {
            return Path.Combine(Application.persistentDataPath,
                "threedragons_save_" + slot + ".json");
        }

        public static SaveData Capture(GameState state)
        {
            SaveData d = new SaveData
            {
                saved_at = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
                scenario_id = state.Scenario.id,
                scenario_name = state.Scenario.year + "년 " + state.Scenario.name_ko,
                player_faction_id = state.PlayerFactionId,
                player_faction_name = state.FactionName(state.PlayerFactionId),
                year = state.Year,
                month = state.Month,
                turn_count = state.TurnCount,
            };
            foreach (FactionState f in state.Factions.Values)
                d.factions.Add(new SaveFaction { id = f.Id, gold = f.Gold, alive = f.Alive });
            foreach (CityState cs in state.Cities.Values)
                d.cities.Add(new SaveCity
                {
                    id = cs.Id, owner = cs.OwnerFactionId,
                    troops = cs.Troops, development = cs.Development,
                });
            foreach (KeyValuePair<string, string> kv in state.OfficerFaction)
            {
                string city;
                state.OfficerCity.TryGetValue(kv.Key, out city);
                d.officers.Add(new SaveOfficer
                {
                    id = kv.Key, faction = kv.Value, city = city ?? "",
                });
            }
            foreach (KeyValuePair<string, int> kv in state.Relations)
                d.relations.Add(new SaveRelation { pair = kv.Key, value = kv.Value });
            d.alliances.AddRange(state.Alliances);
            d.log.AddRange(state.Log);
            return d;
        }

        public static bool Save(GameState state, int slot)
        {
            try
            {
                File.WriteAllText(PathFor(slot),
                    JsonUtility.ToJson(Capture(state), true));
                state.AddLog("슬롯 " + (slot + 1) + "에 저장했습니다.");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("[ThreeDragons] 저장 실패: " + e.Message);
                return false;
            }
        }

        /// <summary>슬롯 메타데이터만 읽습니다. 비어 있으면 null.</summary>
        public static SaveData Peek(int slot)
        {
            try
            {
                string path = PathFor(slot);
                if (!File.Exists(path)) return null;
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            }
            catch (Exception e)
            {
                Debug.LogError("[ThreeDragons] 저장 파일 읽기 실패: " + e.Message);
                return null;
            }
        }

        public static string SlotLabel(int slot)
        {
            SaveData d = Peek(slot);
            if (d == null) return "슬롯 " + (slot + 1) + " — 비어 있음";
            return "슬롯 " + (slot + 1) + " — " + d.scenario_name + " · " +
                   d.player_faction_name + " · " + d.year + "년 " + d.month +
                   "월 (" + d.saved_at + ")";
        }

        /// <summary>저장 데이터를 GameState로 복원합니다. 실패하면 null.</summary>
        public static GameState Load(GameData data, int slot)
        {
            SaveData d = Peek(slot);
            if (d == null) return null;
            Scenario scenario = null;
            foreach (Scenario s in data.Scenarios)
                if (s.id == d.scenario_id) scenario = s;
            if (scenario == null) return null;

            GameState state = GameState.Create(data, scenario, d.player_faction_id);
            state.Year = d.year;
            state.Month = d.month;
            state.TurnCount = d.turn_count;

            foreach (SaveFaction sf in d.factions)
            {
                FactionState f;
                if (state.Factions.TryGetValue(sf.id, out f))
                {
                    f.Gold = sf.gold;
                    f.Alive = sf.alive;
                }
            }
            foreach (SaveCity sc in d.cities)
            {
                CityState cs;
                if (state.Cities.TryGetValue(sc.id, out cs))
                {
                    cs.OwnerFactionId = sc.owner;
                    cs.Troops = sc.troops;
                    cs.Development = sc.development;
                }
            }
            state.OfficerFaction.Clear();
            state.OfficerCity.Clear();
            foreach (SaveOfficer so in d.officers)
            {
                if (!data.OfficerById.ContainsKey(so.id)) continue;
                state.OfficerFaction[so.id] = so.faction;
                if (!string.IsNullOrEmpty(so.city) && state.Cities.ContainsKey(so.city))
                    state.OfficerCity[so.id] = so.city;
            }
            state.Relations.Clear();
            foreach (SaveRelation sr in d.relations)
                state.Relations[sr.pair] = sr.value;
            state.Alliances.Clear();
            foreach (string pair in d.alliances) state.Alliances.Add(pair);
            state.Log.Clear();
            state.Log.AddRange(d.log);
            state.AddLog("저장 데이터를 불러왔습니다. (" + d.saved_at + ")");
            return state;
        }
    }
}
