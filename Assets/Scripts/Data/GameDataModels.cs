using System;
using System.Collections.Generic;

namespace ThreeDragons.Data
{
    // officers.json / cities.json 구조에 맞춘 모델입니다.
    // JsonUtility는 null인 숫자 필드를 0으로 읽으므로, 생몰년 0은 "미상"으로 취급합니다.

    [Serializable]
    public class OfficerStats
    {
        public int leadership;
        public int might;
        public int intelligence;
        public int politics;
        public int charm;
    }

    [Serializable]
    public class Officer
    {
        public string id;
        public string name_ko;
        public string name_en;
        public string name_hanja;
        public string courtesy_ko;
        public string courtesy_en;
        public string faction;
        public int birth; // 0이면 미상
        public int death; // 0이면 미상
        public OfficerStats stats;
        public int household_seed;
        public int housekeeping;
        public string free_home;
        public string portrait_id; // 가상 초상화 id (male_01 등), 없으면 id로 찾음
    }

    [Serializable]
    public class OfficerFile
    {
        public int version;
        public string note;
        public List<Officer> officers;
    }

    [Serializable]
    public class SkillEffects
    {
        public int attack_pct;
        public int defense_pct;
        public int loss_reduction_pct;
        public int develop_bonus;
        public int conscript_pct;
        public int search_bonus;
        public int pacify_bonus;
        public int income_pct;
        public int recruit_bonus;
        public int recruit_resist;
        public int loyalty_drift;
        public int faction_loyalty_drift;
        public int capture_avoid;
    }

    [Serializable]
    public class OfficerSkill
    {
        public string id;
        public string name_ko;
        public string name_en;
        public string category; // unique / generic
        public string description_ko;
        public string description_en;
        public SkillEffects effects;
    }

    [Serializable]
    public class SkillAssignment
    {
        public string officer_id;
        public string skill_id;
    }

    [Serializable]
    public class SkillGenericRule
    {
        public int stat_threshold;
        public int loyal_total_threshold;
        public string fallback;
    }

    [Serializable]
    public class SkillFile
    {
        public int version;
        public string note;
        public SkillGenericRule generic_rule;
        public List<OfficerSkill> skills;
        public List<SkillAssignment> assignments;
    }

    [Serializable]
    public class CityConnection
    {
        public string to;
        public string crossing; // null 가능: yangtze / yellow_river / huai_river / mountain / sea
    }

    [Serializable]
    public class City
    {
        public string id;
        public string name_ko;
        public string name_en;
        public string name_hanja;
        public string province;
        public string modern_name_ko;
        public string modern_name_en;
        public float latitude;
        public float longitude;
        public int importance; // 1~5
        public List<string> terrain;
        public List<CityConnection> connections;
    }

    [Serializable]
    public class Province
    {
        public string id;
        public string name_ko;
        public string name_en;
        public string name_hanja;
        public string capital_city_id;
        public float latitude;
        public float longitude;
        public List<string> city_ids;
    }

    [Serializable]
    public class CityFile
    {
        public int version;
        public string note;
        public List<Province> provinces;
        public List<City> cities;
    }

    // events.json: 연/월 조건으로 발생하는 역사 이벤트.
    // faction_id는 시나리오별 세력 id로 별칭 해소됩니다
    // (Wei=CaoCao, Shu=LiuBei, Wu=SunJian/SunCe/SunQuan, player=선택 주체).
    [Serializable]
    public class EventEffect
    {
        public string type; // gold/troops/morale/development/loyalty/relation/alliance/join_officer
        public string faction_id;
        public string target_faction_id;
        public string officer_id;
        public string city_id; // 비어 있으면 세력 수도(병력) 또는 전 도시(민심/개발도)
        public int amount;
    }

    [Serializable]
    public class EventChoice
    {
        public string label_ko;
        public string label_en;
        public string result_ko;
        public string result_en;
        public List<EventEffect> effects;
    }

    [Serializable]
    public class HistoricalEvent
    {
        public string id;
        public int year;
        public int month;
        public string title_ko;
        public string title_en;
        public string description_ko;
        public string description_en;
        public List<string> related_faction_ids;
        public List<string> required_faction_ids; // 전부 생존해야 발생
        public List<string> required_officer_ids; // 전부 생존해야 발생
        public List<EventEffect> effects;
        public List<EventChoice> choices; // 있으면 2개 선택지
    }

    [Serializable]
    public class EventFile
    {
        public int version;
        public string note;
        public List<HistoricalEvent> events;
    }

    /// <summary>로드가 끝난 게임 데이터 묶음.</summary>
    public class GameData
    {
        public List<Officer> Officers = new List<Officer>();
        public List<City> Cities = new List<City>();
        public List<Province> Provinces = new List<Province>();
        public List<Scenario> Scenarios = new List<Scenario>();
        public List<OfficerSkill> Skills = new List<OfficerSkill>();
        public List<HistoricalEvent> Events = new List<HistoricalEvent>();
        public SkillGenericRule SkillGenericRule;
        public Dictionary<string, OfficerSkill> SkillById =
            new Dictionary<string, OfficerSkill>();
        public Dictionary<string, string> SkillIdByOfficer =
            new Dictionary<string, string>();
        public Dictionary<string, Officer> OfficerById = new Dictionary<string, Officer>();
        public Dictionary<string, City> CityById = new Dictionary<string, City>();
        public Dictionary<string, Province> ProvinceById = new Dictionary<string, Province>();

        public void BuildIndexes()
        {
            OfficerById.Clear();
            if (Officers != null)
                foreach (Officer o in Officers)
                    if (o != null && !string.IsNullOrEmpty(o.id))
                        OfficerById[o.id] = o;
            CityById.Clear();
            if (Cities != null)
                foreach (City c in Cities)
                    if (c != null && !string.IsNullOrEmpty(c.id))
                        CityById[c.id] = c;
            ProvinceById.Clear();
            if (Provinces != null)
                foreach (Province p in Provinces)
                    if (p != null && !string.IsNullOrEmpty(p.id))
                        ProvinceById[p.id] = p;
            SkillById.Clear();
            if (Skills != null)
                foreach (OfficerSkill sk in Skills)
                    if (sk != null && !string.IsNullOrEmpty(sk.id))
                        SkillById[sk.id] = sk;
        }

        /// <summary>
        /// 장수의 특기. 고유 특기 배정이 있으면 그것을, 없으면 능력치 기반
        /// 일반 특기(최고 능력치 85 이상, 합 350 이상이면 충신)를 반환합니다.
        /// 해당 없으면 null입니다. (tools/simulate.py와 동일 규칙)
        /// </summary>
        public OfficerSkill SkillOf(Officer o)
        {
            if (o == null || string.IsNullOrEmpty(o.id)) return null;
            string skillId;
            OfficerSkill skill;
            if (SkillIdByOfficer.TryGetValue(o.id, out skillId) &&
                SkillById.TryGetValue(skillId, out skill))
                return skill;
            if (o.stats == null) return null;
            int threshold = SkillGenericRule != null &&
                            SkillGenericRule.stat_threshold > 0
                ? SkillGenericRule.stat_threshold : 85;
            string genericId = null;
            int best = threshold - 1;
            if (o.stats.leadership > best) { best = o.stats.leadership; genericId = "commander"; }
            if (o.stats.might > best) { best = o.stats.might; genericId = "brave"; }
            if (o.stats.intelligence > best) { best = o.stats.intelligence; genericId = "strategist"; }
            if (o.stats.politics > best) { best = o.stats.politics; genericId = "administrator"; }
            if (o.stats.charm > best) { best = o.stats.charm; genericId = "charismatic"; }
            if (genericId == null)
            {
                int total = o.stats.leadership + o.stats.might +
                            o.stats.intelligence + o.stats.politics +
                            o.stats.charm;
                int loyalThreshold = SkillGenericRule != null &&
                                     SkillGenericRule.loyal_total_threshold > 0
                    ? SkillGenericRule.loyal_total_threshold : 350;
                if (total >= loyalThreshold) genericId = "loyal";
            }
            if (genericId != null && SkillById.TryGetValue(genericId, out skill))
                return skill;
            return null;
        }
    }

    public static class FactionNames
    {
        private static readonly Dictionary<string, string> Ko = new Dictionary<string, string>
        {
            { "Wei", "위" }, { "Shu", "촉" }, { "Wu", "오" }, { "Han", "한" },
            { "Jin", "진" }, { "DongZhuo", "동탁" }, { "YuanShao", "원소" },
            { "YuanShu", "원술" }, { "LuBu", "여포" }, { "LiuBiao", "유표" },
            { "GongsunZan", "공손찬" }, { "GongsunDu", "공손도" },
            { "GongsunYuan", "공손연" }, { "YellowScarves", "황건적" },
            { "Nanman", "남만" }, { "Xianbei", "선비" }, { "Xiongnu", "흉노" },
            { "Wuhuan", "오환" }, { "ShiXie", "사섭" }, { "LiJue", "이각" },
            { "HanFu", "한복" }, { "HanSui", "한수" }, { "LiuYu", "유우" },
            { "LiuYao", "유요" }, { "LiuZhang", "유장" }, { "MaChao", "마초" },
            { "TaoQian", "도겸" }, { "ZhangYang", "장양" }, { "ZhangXiu", "장수" },
            { "KongRong", "공융" }, { "GuoSi", "곽사" }, { "YuanShang", "원상" },
            { "ZhangLu", "장로" },
            { "Other", "기타" }, { "Miscellaneous", "잡항" },
        };

        public static string ToKorean(string faction)
        {
            if (string.IsNullOrEmpty(faction)) return "무소속";
            string ko;
            return Ko.TryGetValue(faction, out ko) ? ko : faction;
        }
    }
}
