using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>
    /// UI 문자열 다국어 테이블 (한국어/English).
    /// 주요 메뉴·버튼·패널 제목부터 분리했고, 게임 내부 로그/결과 문장 등
    /// 일부 긴 문장은 아직 한국어입니다. 새 문자열은 여기에 키를 추가해 쓰세요.
    /// 장수/도시/주/시나리오/세력 이름은 데이터의 name_ko/name_en을 씁니다.
    /// </summary>
    public static class L
    {
        public const string Korean = "ko";
        public const string English = "en";

        public static string Language = Korean;
        public static bool IsEnglish { get { return Language == English; } }

        /// <summary>언어가 바뀌면 발생. 화면 재구성에 씁니다.</summary>
        public static event Action LanguageChanged;

        public static void SetLanguage(string language)
        {
            string next = language == English ? English : Korean;
            if (Language == next) return;
            Language = next;
            if (LanguageChanged != null) LanguageChanged();
        }

        private static readonly Dictionary<string, string[]> Table =
            new Dictionary<string, string[]>
        {
            // key: { 한국어, English }
            { "tab_officers", new[] { "장수", "Officers" } },
            { "tab_map", new[] { "지도", "Map" } },
            { "end_turn", new[] { "턴 종료", "End Turn" } },
            { "menu_save", new[] { "저장", "Save" } },
            { "menu_load", new[] { "불러오기", "Load" } },
            { "menu_recruit", new[] { "등용", "Recruit" } },
            { "menu_diplomacy", new[] { "외교", "Diplomacy" } },
            { "menu_log", new[] { "기록", "Log" } },
            { "menu_settings", new[] { "설정", "Settings" } },
            { "menu_help", new[] { "도움말", "Help" } },
            { "menu_title", new[] { "타이틀", "Title" } },
            { "new_game", new[] { "새 게임", "New Game" } },
            { "officer_codex", new[] { "장수 도감", "Officer Codex" } },
            { "view_map", new[] { "지도 보기", "View Map" } },
            { "subtitle", new[] {
                "삼 국 지 — 장수 1,000명과 도시 120개의 천하 쟁패",
                "Three Kingdoms — 1,000 officers, 120 cities, one realm" } },
            { "back", new[] { "← 뒤로", "← Back" } },
            { "close", new[] { "닫기", "Close" } },
            { "select_scenario", new[] { "시나리오를 선택하세요", "Select a Scenario" } },
            { "select_faction", new[] { "세력을 선택하세요", "Select a Faction" } },
            { "load_title", new[] { "저장 데이터 불러오기", "Load Saved Game" } },
            { "save_title", new[] { "저장하기", "Save Game" } },
            { "settings_title", new[] { "설정", "Settings" } },
            { "help_title", new[] { "도움말", "How to Play" } },
            { "bgm_volume", new[] { "배경음악 볼륨", "BGM Volume" } },
            { "sfx_volume", new[] { "효과음 볼륨", "SFX Volume" } },
            { "mute", new[] { "음소거", "Mute" } },
            { "language", new[] { "언어", "Language" } },
            { "resolution", new[] { "해상도", "Resolution" } },
            { "fullscreen", new[] { "전체화면", "Fullscreen" } },
            { "resolution_note", new[] {
                "해상도/전체화면은 PC 빌드에서만 적용됩니다.",
                "Resolution/fullscreen apply on PC builds only." } },
            { "year", new[] { "년", "" } },
            { "month", new[] { "월", "" } },
            { "cities_unit", new[] { "개", "" } },
            { "officers_unit", new[] { "명", "" } },
            { "city", new[] { "도시", "Cities" } },
            { "officer", new[] { "장수", "Officers" } },
            { "troops", new[] { "병력", "Troops" } },
            { "gold", new[] { "자금", "Gold" } },
            { "development", new[] { "개발도", "Development" } },
            { "monthly_income", new[] { "월수입", "Monthly income" } },
            { "owner", new[] { "소유", "Owner" } },
            { "none", new[] { "없음", "None" } },
            { "connected_cities", new[] { "연결된 도시", "Connected Cities" } },
            { "move", new[] { "[이동]", "[Move]" } },
            { "attack", new[] { "[공격]", "[Attack]" } },
            { "allied", new[] { "[동맹]", "[Allied]" } },
            { "select_city_hint", new[] {
                "지도에서 도시를 선택하세요.", "Select a city on the map." } },
            { "map_hint", new[] {
                "드래그: 이동 · 휠/핀치: 줌 · 도시 클릭: 정보",
                "Drag: pan · Wheel/pinch: zoom · Click a city" } },
            { "province", new[] { "소속", "Province" } },
            { "modern_name", new[] { "현대 지명", "Modern name" } },
            { "importance", new[] { "중요도", "Importance" } },
            { "terrain", new[] { "지형", "Terrain" } },
            { "coordinates", new[] { "좌표", "Coordinates" } },
            { "capital", new[] { "★ 수도", "★ Capital" } },
            { "crossing_yangtze", new[] { "장강 도하", "Yangtze crossing" } },
            { "crossing_yellow", new[] { "황하 도하", "Yellow River crossing" } },
            { "crossing_huai", new[] { "회수 도하", "Huai River crossing" } },
            { "crossing_mountain", new[] { "산길", "Mountain pass" } },
            { "crossing_sea", new[] { "해로", "Sea route" } },
            { "filter_all", new[] { "전체", "All" } },
            { "filter_other", new[] { "기타", "Other" } },
            { "search_placeholder", new[] {
                "이름 검색 (한글/영문/한자)", "Search name (KO/EN/Hanja)" } },
            { "sort", new[] { "정렬:", "Sort:" } },
            { "stat_leadership", new[] { "통솔", "Leadership" } },
            { "stat_might", new[] { "무력", "Might" } },
            { "stat_intelligence", new[] { "지력", "Intelligence" } },
            { "stat_politics", new[] { "정치", "Politics" } },
            { "stat_charm", new[] { "매력", "Charm" } },
            { "stat_name", new[] { "이름", "Name" } },
            { "faction", new[] { "세력", "Faction" } },
            { "courtesy", new[] { "자", "Courtesy name" } },
            { "select_officer_hint", new[] {
                "왼쪽 목록에서 장수를 선택하세요.",
                "Select an officer from the list." } },
            { "recruit_title", new[] { "재야 장수 등용", "Recruit Free Officers" } },
            { "diplomacy_title", new[] { "외교", "Diplomacy" } },
            { "log_title", new[] { "이벤트 기록", "Event Log" } },
            { "victory", new[] { "승리!", "Victory!" } },
            { "defeat", new[] { "패배", "Defeat" } },
            { "restart", new[] { "처음부터 다시 시작", "Restart" } },
            { "ruler_unknown", new[] { "군주 미정", "Ruler TBD" } },
            { "morale", new[] { "민심", "Morale" } },
            { "loyalty", new[] { "충성도", "Loyalty" } },
            { "age", new[] { "나이", "Age" } },
            { "age_unknown", new[] { "나이 미상", "Age unknown" } },
            { "city_commands", new[] { "도시 명령 (턴당 1회)", "City Command (once/turn)" } },
            { "cmd_develop", new[] { "개발", "Develop" } },
            { "cmd_conscript", new[] { "징병", "Conscript" } },
            { "cmd_search", new[] { "수색", "Search" } },
            { "cmd_pacify", new[] { "민심 안정", "Pacify" } },
            { "cmd_done", new[] { "이번 턴 명령 완료", "Command done this turn" } },
            { "reward", new[] { "포상", "Reward" } },
            { "move_officer", new[] { "장수 이동", "Move Officer" } },
            { "prisoner_title", new[] { "포로 처우", "Prisoners" } },
            { "prisoner_recruit", new[] { "등용 시도", "Try to recruit" } },
            { "prisoner_release", new[] { "석방", "Release" } },
            { "alert_title", new[] { "알림", "News" } },
            { "dead", new[] { "사망", "Deceased" } },
            { "prisoner", new[] { "포로", "Prisoner" } },
            { "unaffiliated", new[] { "재야", "Unaffiliated" } },
        };

        public static string Get(string key)
        {
            string[] pair;
            if (!Table.TryGetValue(key, out pair)) return key;
            return IsEnglish ? pair[1] : pair[0];
        }

        // ----- 데이터 이름 (name_ko / name_en 전환) -----

        public static string Name(Officer o)
        {
            if (o == null) return "";
            return IsEnglish && !string.IsNullOrEmpty(o.name_en) ? o.name_en : o.name_ko;
        }

        public static string Name(City c)
        {
            if (c == null) return "";
            return IsEnglish && !string.IsNullOrEmpty(c.name_en) ? c.name_en : c.name_ko;
        }

        public static string Name(Province p)
        {
            if (p == null) return "";
            return IsEnglish && !string.IsNullOrEmpty(p.name_en) ? p.name_en : p.name_ko;
        }

        public static string Name(Scenario s)
        {
            if (s == null) return "";
            return IsEnglish && !string.IsNullOrEmpty(s.name_en) ? s.name_en : s.name_ko;
        }

        public static string Name(ScenarioFaction f)
        {
            if (f == null) return "";
            return IsEnglish && !string.IsNullOrEmpty(f.name_en) ? f.name_en : f.name_ko;
        }

        /// <summary>officers.json의 faction 코드(Wei/Shu/...) 표시 이름.</summary>
        public static string FactionCodeName(string faction)
        {
            if (string.IsNullOrEmpty(faction))
                return IsEnglish ? "Unaffiliated" : "무소속";
            return IsEnglish ? faction : FactionNames.ToKorean(faction);
        }

        /// <summary>"190년" / "190" 처럼 연도 표기.</summary>
        public static string YearText(int year)
        {
            return IsEnglish ? year.ToString() : year + "년";
        }

        public static string YearMonthText(int year, int month)
        {
            return IsEnglish
                ? year + "/" + month.ToString("00")
                : year + "년 " + month + "월";
        }
    }
}
