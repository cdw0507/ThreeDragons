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
    }

    [Serializable]
    public class OfficerFile
    {
        public int version;
        public string note;
        public List<Officer> officers;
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

    /// <summary>로드가 끝난 게임 데이터 묶음.</summary>
    public class GameData
    {
        public List<Officer> Officers = new List<Officer>();
        public List<City> Cities = new List<City>();
        public List<Province> Provinces = new List<Province>();
        public List<Scenario> Scenarios = new List<Scenario>();
        public Dictionary<string, Officer> OfficerById = new Dictionary<string, Officer>();
        public Dictionary<string, City> CityById = new Dictionary<string, City>();
        public Dictionary<string, Province> ProvinceById = new Dictionary<string, Province>();

        public void BuildIndexes()
        {
            OfficerById.Clear();
            foreach (Officer o in Officers) OfficerById[o.id] = o;
            CityById.Clear();
            foreach (City c in Cities) CityById[c.id] = c;
            ProvinceById.Clear();
            foreach (Province p in Provinces) ProvinceById[p.id] = p;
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
