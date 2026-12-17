using System;
using System.Collections.Generic;

namespace ThreeDragons.Data
{
    // scenarios.json 구조에 맞춘 모델입니다.

    [Serializable]
    public class ScenarioFaction
    {
        public string id;
        public string name_ko;
        public string name_en;
        public string ruler_officer_id; // 비어 있으면 군주 미지정
        public string color;            // "#rrggbb"
        public string capital_city_id;
        public ScenarioFaction WithCapital(string city)
        {
            var copy=(ScenarioFaction)MemberwiseClone();
            copy.capital_city_id=city;
            return copy;
        }
        public bool playable;
        // officers.json의 faction 값 중 이 세력으로 편입할 것들
        public List<string> officer_source_factions;
    }

    [Serializable]
    public class ScenarioCityOwner
    {
        public string city_id;
        public string faction_id;
    }

    [Serializable]
    public class ScenarioOfficerOverride
    {
        public string officer_id;
        public string faction_id;
        public string city_id;
    }

    [Serializable]
    public class Scenario
    {
        public string id;
        public string name_ko;
        public string name_en;
        public int year;
        public int start_month;
        public string description_ko;
        public string description_en;
        public List<ScenarioFaction> factions;
        public List<ScenarioCityOwner> city_owners;
        public List<ScenarioOfficerOverride> officer_overrides;
    }

    [Serializable]
    public class ScenarioFile
    {
        public int version;
        public string note;
        public List<Scenario> scenarios;
    }
}
