using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>
    /// UI 문자열 다국어 테이블 (한국어/English).
    /// 메뉴·버튼·패널 제목과 이벤트 로그/결과 문장까지 키로 분리했습니다.
    /// 새 문자열은 여기에 키를 추가해 쓰세요. 단, 이미 기록된 로그 문장은
    /// 기록 당시 언어로 남습니다.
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
                "삼 국 지 — 장수 1,015명과 도시 120개의 천하 쟁패",
                "Three Kingdoms — 1,015 officers, 120 cities, one realm" } },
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
            { "skill", new[] { "특기", "Skill" } },
            { "skill_none", new[] { "없음", "None" } },
            { "age", new[] { "나이", "Age" } },
            { "age_unknown", new[] { "나이 미상", "Age unknown" } },
            { "city_commands", new[] { "도시 명령 (턴당 1회)", "City Command (once/turn)" } },
            { "cmd_develop", new[] { "개발", "Develop" } },
            { "cmd_conscript", new[] { "징병", "Conscript" } },
            { "cmd_search", new[] { "수색", "Search" } },
            { "cmd_pacify", new[] { "민심 안정", "Pacify" } },
            { "cmd_cultivate_auto", new[] { "개간 자동", "Cultivate (auto)" } },
            { "cmd_cultivate_manual", new[] { "개간 직접 (미니게임)", "Cultivate (farm game)" } },
            { "cmd_commerce_auto", new[] { "상업 자동", "Commerce (auto)" } },
            { "cmd_commerce_manual", new[] { "상업 직접 (룰렛)", "Commerce (roulette)" } },
            { "commerce", new[] { "상업", "Commerce" } },
            { "cmd_train_auto", new[] { "훈련 자동", "Train (auto)" } },
            { "cmd_train_manual", new[] { "훈련 직접 (부대 지휘)", "Train (squad drill)" } },
            { "minigame_pass_auto", new[] { "패스 (자동 처리)", "Pass (auto)" } },
            { "training_title", new[] { "{0} 훈련 — 현재 {1} · 지휘 {2} (통솔 {3})", "{0} Training — now {1} · {2} (Leadership {3})" } },
            { "training_hint", new[] { "흩어진 부대를 골라 같은 표식의 진형 자리로 이동시키세요. 충원 부대(+)는 빈틈에 배치합니다.", "Pick a scattered squad, then its matching formation slot. Reinforcements (+) fill the gaps." } },
            { "training_intro", new[] { "부대 지휘 타이밍 훈련입니다.\n진형 신호에 맞춰 부대 8개와 충원 부대 2개를 제자리로 이동시키세요. 빨리 정확히 갖출수록 성과가 좋고, 퍼펙트급에서 통솔 경험치가 크게 쌓입니다.\n자동훈련은 담당 통솔 비례 상한(최대 90)만 유지하고 경험치가 거의 오르지 않지만, 직접 훈련은 상한 95까지 갑니다.\n지휘 장수 통솔 {1} — 제한 시간 {2}초 · 비용 자금 {0}. 언제든 패스해 자동 처리로 넘길 수 있습니다.", "Squad-command timing drill.\nMove 8 squads and 2 reinforcement squads into formation on the signal. Faster and more accurate is better; a Perfect grade grants large Leadership EXP.\nAuto training only holds a leadership-based cap (max 90) with almost no EXP, while manual training can reach 95.\nCommander Leadership {1} — {2}s limit · cost {0} gold. You may pass to auto handling at any time." } },
            { "training_start", new[] { "진형 신호!", "Formation signal!" } },
            { "training_signal", new[] { "진형 신호! 부대를 제자리로!", "Signal! Squads to your places!" } },
            { "training_unit", new[] { "부대 {0}", "Squad {0}" } },
            { "training_unit_reinforce", new[] { "충원 {0}", "Reinforce {0}" } },
            { "training_slot", new[] { "자리 {0}", "Slot {0}" } },
            { "training_slot_gap", new[] { "빈틈 {0}", "Gap {0}" } },
            { "training_slot_done", new[] { "{0} 배치 완료", "{0} in place" } },
            { "training_selected", new[] { "부대 {0} 선택 — 같은 표식의 자리를 누르세요.", "Squad {0} selected — tap its matching slot." } },
            { "training_wrong", new[] { "부대 {0}은(는) 자리 {1}이 아닙니다! (실수 {2}, -2초)", "Squad {0} does not belong in slot {1}! (mistakes {2}, -2s)" } },
            { "training_progress", new[] { "진형 배치 {0}/{1} · 실수 {2}", "Placed {0}/{1} · mistakes {2}" } },
            { "training_time", new[] { "남은 시간 {0}초 · 배치 {1}/{2} · 실수 {3}", "{0}s left · placed {1}/{2} · mistakes {3}" } },
            { "training_cannot", new[] { "훈련을 적용할 수 없습니다.", "Training could not be applied." } },
            { "log_cmd_train", new[] { "{0} 자동 훈련 ({1}): 훈련치 {2} → {3}", "{0} auto training ({1}): training {2} → {3}" } },
            { "travel_title_bandit", new[] { "이동 중 이벤트 — 도적 급습", "Travel Event — Bandit Raid" } },
            { "travel_title_huatuo", new[] { "이동 중 이벤트 — 화타와의 만남", "Travel Event — Meeting Hua Tuo" } },
            { "travel_title_treasure", new[] { "이동 중 이벤트 — 보물 발견", "Travel Event — Treasure Found" } },
            { "travel_title_free_officer", new[] { "이동 중 이벤트 — 재야 인물 조우", "Travel Event — Free Officer" } },
            { "travel_title_merchant", new[] { "이동 중 이벤트 — 상인행렬", "Travel Event — Merchant Caravan" } },
            { "travel_desc_bandit", new[] { "{0}이(가) {1}에서 {2}(으)로 이동하던 중, 치안 {3}인 들판에서 도적이 상인행렬을 급습하는 것을 목격했습니다. 도와주면 보물·개인돈·공적과 상인 호의를 얻을 수 있지만 부상 위험이 있습니다.", "While traveling from {1} to {2} (route security {3}), {0} sees bandits raiding a merchant caravan. Helping may earn treasure, personal gold, merit and merchant goodwill, but risks injury." } },
            { "travel_desc_huatuo", new[] { "{0}이(가) {1}에서 {2}(으)로 이동하던 중 명의 화타를 만났습니다. 치료를 받으면 병이 낫고 기력이 회복되며, 드물게 건강·수명 보너스를 얻을 수 있습니다.", "While traveling from {1} to {2}, {0} meets the famed physician Hua Tuo. Treatment cures illness, restores stamina, and may rarely grant health or longevity." } },
            { "travel_desc_treasure", new[] { "{0}이(가) {1}에서 {2}(으)로 이동하던 중 길가의 폐허에서 보물로 보이는 상자를 발견했습니다.", "While traveling from {1} to {2}, {0} finds a treasure chest in roadside ruins." } },
            { "travel_desc_free_officer", new[] { "{0}이(가) {1}에서 {2}(으)로 이동하던 중 재야 인물 {4}을(를) 만났습니다. 말을 걸면 친밀도가 오르고 목적지 주점에서 다시 만날 수 있으며, 드물게 바로 합류합니다.", "While traveling from {1} to {2}, {0} meets the free officer {4}. Talking raises affinity, lets you meet again at the destination tavern, and may rarely recruit them at once." } },
            { "travel_desc_merchant", new[] { "{0}이(가) {1}에서 {2}(으)로 이동하던 중 상인행렬과 동행할 기회를 얻었습니다. 개인돈 50을 투자하면 지력이 높을수록 이익을 볼 확률이 오릅니다.", "While traveling from {1} to {2}, {0} can join a merchant caravan. Investing 50 personal gold may profit, with higher intelligence improving the odds." } },
            { "travel_choice_help", new[] { "상인행렬을 도와준다", "Help the caravan" } },
            { "travel_choice_pass_by", new[] { "그냥 지나친다", "Pass by" } },
            { "travel_choice_treatment", new[] { "화타에게 치료받는다", "Receive treatment" } },
            { "travel_choice_decline", new[] { "정중히 사양한다", "Politely decline" } },
            { "travel_choice_take", new[] { "보물을 챙긴다", "Take the treasure" } },
            { "travel_choice_leave", new[] { "주인을 찾아 남겨둔다", "Leave it for its owner" } },
            { "travel_choice_talk", new[] { "말을 걸어본다", "Strike up a conversation" } },
            { "travel_choice_escort", new[] { "동행하며 투자한다 (개인돈 50)", "Escort and invest (50 personal gold)" } },
            { "travel_log_bandit_pass", new[] { "{0}은(는) 도적 급습을 피해 {1}(으)로 이동했습니다.", "{0} avoided the bandit raid and reached {1}." } },
            { "travel_log_bandit_win", new[] { "{0}이(가) 도적을 물리치고 상인행렬을 구했습니다. 개인돈 +{1}, 공적 +{2}, 상인 호의 상승.", "{0} defeated the bandits and saved the caravan. Personal gold +{1}, merit +{2}, merchant goodwill up." } },
            { "travel_log_bandit_lose", new[] { "{0}이(가) 도적과 싸웠으나 물러났습니다. 개인돈 -{1}, {2}.", "{0} fought the bandits but had to retreat. Personal gold -{1}, {2}." } },
            { "travel_injured", new[] { "부상(가벼운 병)", "injured (light illness)" } },
            { "travel_unhurt", new[] { "큰 부상 없음", "no serious injury" } },
            { "travel_log_item_gain", new[] { " 상인이 보물 {0}을(를) 사례로 건넸습니다!", " The merchant gifted the treasure {0}!" } },
            { "travel_log_huatuo_decline", new[] { "{0}은(는) 화타의 치료를 사양하고 길을 재촉했습니다.", "{0} declined Hua Tuo treatment and hurried on." } },
            { "travel_log_huatuo", new[] { "{0}이(가) 화타에게 치료받았습니다. 사례 개인돈 -{1}, {2}, 기력 {3}.", "{0} was treated by Hua Tuo. Fee -{1} personal gold, {2}, stamina {3}." } },
            { "travel_cured", new[] { "병 완치", "illness cured" } },
            { "travel_refreshed", new[] { "몸이 가벼워짐", "body refreshed" } },
            { "travel_log_life_bonus", new[] { " 양생법을 배워 수명 보너스 +{0}년이 되었습니다!", " Learned health regimen: longevity bonus now +{0} years!" } },
            { "travel_log_health_exp", new[] { " 건강 비결을 배워 무력 경험치가 올랐습니다.", " Learned health secrets: Might EXP up." } },
            { "travel_log_treasure_leave", new[] { "{0}은(는) 보물을 남겨두고 주인을 찾도록 표식을 남겼습니다. 공적·매력 경험치 상승.", "{0} left the treasure marked for its owner. Merit and Charm EXP up." } },
            { "travel_log_treasure_item", new[] { "{0}이(가) 보물 {1}을(를) 발견했습니다!", "{0} discovered the treasure {1}!" } },
            { "travel_log_treasure_gold", new[] { "{0}이(가) 보물 상자에서 개인돈 {1}을(를) 얻었습니다.", "{0} gained {1} personal gold from the treasure chest." } },
            { "travel_log_free_pass", new[] { "{0}은(는) 재야 인물 {1}과(와) 짧게 인사만 나누고 지나쳤습니다.", "{0} exchanged brief greetings with {1} and passed by." } },
            { "travel_log_free_joined", new[] { "{0}의 권유로 재야 인물 {1}이(가) {2}에 합류했습니다!", "Persuaded by {0}, free officer {1} joined {2}!" } },
            { "travel_log_free_met", new[] { "{0}이(가) 재야 인물 {1}과(와) 친해졌습니다. {2} 주점에서 다시 만날 수 있습니다.", "{0} befriended free officer {1}. Meet again at the {2} tavern." } },
            { "travel_log_merchant_pass", new[] { "{0}은(는) 상인행렬과 동행하지 않고 이동했습니다.", "{0} traveled on without the caravan." } },
            { "travel_log_merchant_help", new[] { "{0}이(가) 상인행렬을 호위했습니다. 상인 호의 상승.", "{0} escorted the caravan. Merchant goodwill up." } },
            { "travel_log_merchant_win", new[] { "{0}의 상인행렬 투자가 성공했습니다. 투자 {1}, 이익 +{2}, 상인 호의 상승.", "{0} caravan investment succeeded. Stake {1}, profit +{2}, merchant goodwill up." } },
            { "travel_log_merchant_lose", new[] { "{0}의 상인행렬 투자가 실패했습니다. 개인돈 -{1}.", "{0} caravan investment failed. Personal gold -{1}." } },
            { "log_training_result", new[] { "{0} 직접 훈련 ({1}): 훈련치 {2} → {3} · 등급 {4} · 통솔 경험치 +{5} · 공적 +{6}", "{0} manual training ({1}): training {2} → {3} · grade {4} · Leadership EXP +{5} · merit +{6}" } },
            { "cmd_security_manual", new[] { "치안 직접 (타워디펜스)", "Security (tower defense)" } },
            { "personal_gold", new[] { "개인돈", "Personal gold" } },
            { "merit", new[] { "공적", "Merit" } },
            { "rank", new[] { "계급", "Rank" } },
            { "rank_0", new[] { "종사", "Attendant" } },
            { "rank_1", new[] { "부장", "Lieutenant" } },
            { "rank_2", new[] { "교위", "Colonel" } },
            { "rank_3", new[] { "중랑장", "General of the Household" } },
            { "rank_4", new[] { "장군", "General" } },
            { "rank_5", new[] { "대장군", "Grand General" } },
            { "log_promotion", new[] { "{0}이(가) 공적 {2}로 {1}(으)로 진급했습니다!", "{0} promoted to {1} with {2} merit!" } },
            { "grade_label", new[] { "성과 등급: {0}", "Grade: {0}" } },
            { "grade_normal", new[] { "보통", "Normal" } },
            { "grade_great", new[] { "우수", "Great" } },
            { "grade_perfect", new[] { "퍼펙트", "Perfect" } },
            { "log_stat_growth", new[] { "{0}의 {1} 능력이 성장했습니다 (성장 +{2})", "{0}'s {1} grew (growth +{2})" } },
            { "bs_horse_escape", new[] { "명마 덕에 화살을 피하며 퇴각합니다!", "The famous horse dodges the arrows!" } },
            { "life_market", new[] { "시장 (명품)", "Market (luxury)" } },
            { "life_tavern", new[] { "주점 (만남)", "Tavern (meet)" } },
            { "life_market_title", new[] { "{0} 시장 — 명품", "{0} Market — Luxury Goods" } },
            { "life_tavern_title", new[] { "{0} 주점", "{0} Tavern" } },
            { "life_buyer", new[] { "구매자 {0} · 개인돈 {1} · 보유: {2}", "Buyer {0} · personal gold {1} · owns: {2}" } },
            { "life_no_officer", new[] { "이 도시에 아군 장수가 없습니다.", "No officer of yours in this city." } },
            { "life_change_buyer", new[] { "구매자 바꾸기", "Change buyer" } },
            { "life_kind_weapon", new[] { "유명 무기", "Famous weapon" } },
            { "life_kind_horse", new[] { "명마", "Famous horse" } },
            { "life_kind_treasure", new[] { "보물", "Treasure" } },
            { "life_item_row", new[] { "[{0}] {1} — 개인돈 {2} · {3}", "[{0}] {1} — {2} personal gold · {3}" } },
            { "life_item_horse", new[] { "후퇴전 퇴각 보장", "Guaranteed retreat" } },
            { "life_item_stat", new[] { "{0} +{1}", "{0} +{1}" } },
            { "life_bought", new[] { "{0}을(를) 구입했습니다.", "Bought {0}." } },
            { "life_cannot_buy", new[] { "개인돈이 부족하거나 이미 팔린 명품입니다.", "Not enough personal gold, or already sold." } },
            { "life_tavern_hint", new[] { "실제로 이 도시에 있는 장수만 보입니다. 대화·술 대접으로 친밀도를 올리세요.", "Only officers actually in this city appear. Talk or buy drinks to raise affinity." } },
            { "life_tavern_empty", new[] { "주점에 아는 얼굴이 없습니다.", "No familiar faces in the tavern." } },
            { "life_here_own", new[] { "아군 · 이 도시 배치", "Yours · stationed here" } },
            { "life_here_visitor", new[] { "{0} · {1}차 방문 중", "{0} · visiting for {1}" } },
            { "life_here_free", new[] { "재야 · 연고지 근처", "Free officer · near home" } },
            { "life_reason_scout", new[] { "정찰", "scouting" } },
            { "life_reason_market", new[] { "명품 구입", "luxury shopping" } },
            { "life_reason_wander", new[] { "유랑", "wandering" } },
            { "life_person_row", new[] { "{0} — {1} · 친밀도 {2}", "{0} — {1} · affinity {2}" } },
            { "life_talk", new[] { "대화하기", "Talk" } },
            { "life_drink", new[] { "술 대접 (개인돈 10)", "Buy drinks (10 gold)" } },
            { "life_recruit", new[] { "등용 시도 (자금 {0})", "Recruit attempt ({0} gold)" } },
            { "life_talked", new[] { "{0}와(과) 이야기를 나눴습니다.", "You talked with {0}." } },
            { "life_drank", new[] { "{0}에게 술을 대접했습니다.", "You bought {0} drinks." } },
            { "life_no_personal_gold", new[] { "개인돈이 부족합니다.", "Not enough personal gold." } },
            { "life_cannot_recruit", new[] { "등용을 시도할 수 없습니다 (자금 부족 등).", "Cannot attempt recruitment (funds etc.)." } },
            { "officer_items", new[] { "보유 명품: {0}", "Luxury items: {0}" } },
            { "officer_growth", new[] { "능력 성장 합계 +{0}", "Total stat growth +{0}" } },
            { "officer_career", new[] { "{0} · 공적 {1} · 개인돈 {2}", "{0} · merit {1} · personal gold {2}" } },
            { "cultivation", new[] { "개간", "Cultivation" } },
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


            // ----- 유지보수 자동화 / 병종 -----
            { "menu_management", new[] { "내정·병종", "Upkeep & Units" } },
            { "management_title", new[] { "유지보수 구독 · 병종 구성", "Maintenance Subscriptions · Unit Mix" } },
            { "auto_scout", new[] { "정탐 (국경 인접 1칸 도시 정보, 공격 판단 +4%)", "Scouting (adjacent border-city intel, +4% attack judgment)" } },
            { "auto_security", new[] { "치안 (자동 상한은 담당 능력 비례, 도적 방지)", "Security (auto cap scales with officer stats, stops bandits)" } },
            { "auto_water", new[] { "치수 (재해 피해 빠른 복구)", "Waterworks (fast disaster recovery)" } },
            { "auto_training", new[] { "훈련 (자동 상한은 담당 통솔 비례, 감쇠 방지)", "Training (auto cap scales with leadership, prevents decay)" } },
            { "auto_search", new[] { "자동탐색 (수치로만 재야 장수 목격/발견 확률 유지, 수동 슬롯보다 낮음)", "Auto-search (numeric free-officer sightings only, lower than manual slot)" } },
            { "cmd_search_manual", new[] { "탐색 직접 (슬롯머신)", "Search manually (slot machine)" } },
            { "slot_title", new[] { "{0} 탐색 — 슬롯머신", "{0} Search — Slot Machine" } },
            { "slot_intro", new[] { "자동탐색 구독은 수치로만 목격 확률을 유지합니다. 직접 탐색하면 슬롯머신이 열립니다. 같은 무늬가 겹칠수록 돈을 많이 따고 구경꾼이 모이며, 구경꾼이 많을수록 재야 인물을 만날 확률이 오릅니다. 탐색 명령 비용 {0}.", "Auto-search keeps sighting odds numeric only. Manual search opens the slot machine. Matching symbols win gold and draw a crowd; a bigger crowd raises the chance of meeting a free officer. Search cost {0}." } },
            { "slot_info", new[] { "{0} · 개인돈 {1} · 베팅 {2} · 남은 플레이 {3} · 구경꾼 {4}명 · 순이익 {5}", "{0} · personal gold {1} · bet {2} · plays left {3} · crowd {4} · net {5}" } },
            { "slot_bet", new[] { "베팅 {0}", "Bet {0}" } },
            { "slot_spin", new[] { "돌리기", "Spin" } },
            { "slot_extra", new[] { "추가 플레이 (개인돈 20)", "Extra play (20 gold)" } },
            { "slot_extra_bought", new[] { "추가 플레이를 샀습니다.", "Bought an extra play." } },
            { "slot_finish", new[] { "마치고 구경꾼 속에서 찾기", "Finish and search the crowd" } },
            { "slot_jackpot", new[] { "세 무늬 일치! {0} 획득, 구경꾼 +{1}명", "Three of a kind! Won {0}, crowd +{1}" } },
            { "slot_pair", new[] { "두 무늬 일치! {0} 획득, 구경꾼 +{1}명", "Pair! Won {0}, crowd +{1}" } },
            { "slot_miss", new[] { "꽝. 그래도 구경꾼 +{0}명", "Miss. Crowd +{0} anyway" } },
            { "slot_cannot", new[] { "탐색 결과를 적용할 수 없습니다.", "Cannot apply the search result." } },
            { "log_auto_search_found", new[] { "[자동탐색] {0}이(가) {2} 근처에서 재야 장수 {1}을(를) 목격했습니다. 주점에서 만날 수 있습니다.", "[Auto-search] {0} sighted free officer {1} near {2}. Meet them at the tavern." } },
            { "log_slot_none", new[] { "{0}에서 {1}이(가) 슬롯머신으로 구경꾼 {2}명을 모았지만 재야 인물을 만나지 못했습니다.", "In {0}, {1} drew a crowd of {2} at the slot machine but met no free officer." } },
            { "log_slot_met", new[] { "{0}에서 {1}이(가) 구경꾼 {3}명 속에서 재야 장수 {2}을(를) 만났습니다. 주점에서 다시 볼 수 있습니다.", "In {0}, {1} met free officer {2} among a crowd of {3}. See them again at the tavern." } },
            { "log_slot_recruited", new[] { "{0}에서 {1}이(가) 구경꾼 {3}명 속에서 재야 장수 {2}을(를) 만나 등용했습니다!", "In {0}, {1} met and recruited free officer {2} among a crowd of {3}!" } },
            { "auto_cultivation", new[] { "자동개간 (미니게임 없이 담당 정치 비례 상한까지 유지/상승, 쌀수입)", "Auto-cultivation (no mini-game; cap scales with politics, rice income)" } },
            { "auto_commerce", new[] { "자동상업 (상한은 담당 지력 비례, 수동 룰렛이 상위 성과)", "Auto-commerce (cap scales with intelligence; manual roulette can exceed it)" } },
            { "auto_cap_note", new[] { "자동 성과 상한은 담당 장수 능력치에 비례합니다. 예: 정치·지력 100이면 개간·상업 상한 100, 능력치가 낮으면 상한도 낮습니다. 도시 패널에서 담당관을 지정할 수 있고, 지정하지 않으면 항목별 최고 장수가 자동 선정됩니다. 경험치는 자동으로 거의 오르지 않습니다.", "Auto caps scale with the assigned officer stats. Politics/intelligence 100 gives cultivation/commerce cap 100; low stats mean a low cap. Assign an officer in the city panel, or the best officer per item is chosen automatically. Auto work grants almost no experience." } },
            { "auto_officer_row", new[] { "자동 담당관: {0} · 상한 치안 {1}/훈련 {2}/개간 {3}/상업 {4} · 치수 복구 {5}/월", "Auto officer: {0} · caps security {1}/training {2}/cultivation {3}/commerce {4} · water repair {5}/mo" } },
            { "auto_officer_auto", new[] { "자동 선정 (항목별 최고 장수)", "Auto (best officer per item)" } },
            { "auto_officer_button", new[] { "담당관 지정: {0} (눌러서 변경)", "Assign auto officer: {0} (tap to change)" } },
            { "auto_due", new[] { "월 구독료 예상: {0} (도시 {1}개)", "Estimated monthly subscription: {0} ({1} cities)" } },
            { "unit_preset", new[] { "병종 프리셋", "Unit preset" } },
            { "preset_balanced", new[] { "균형형", "Balanced" } },
            { "preset_infantry", new[] { "보병형", "Infantry" } },
            { "preset_archer", new[] { "궁병형", "Archer" } },
            { "preset_cavalry", new[] { "기병형", "Cavalry" } },
            { "preset_siege", new[] { "공성형", "Siege" } },
            { "preset_custom", new[] { "사용자 설정", "Custom" } },
            { "unit_infantry", new[] { "보병", "Infantry" } },
            { "unit_archer", new[] { "궁병", "Archers" } },
            { "unit_repeater", new[] { "연노병", "Repeater crossbows" } },
            { "unit_cavalry", new[] { "기마병", "Cavalry" } },
            { "unit_heavy_cav", new[] { "중장기마병", "Heavy cavalry" } },
            { "unit_catapult", new[] { "투석거", "Catapults" } },
            { "unit_ram", new[] { "충차", "Battering rams" } },
            { "unit_ratio_row", new[] { "{0} {1}%", "{0} {1}%" } },
            { "unit_due", new[] { "병종 유지비 프리미엄 예상: 월 {0} (음수면 환급)", "Unit upkeep premium estimate: {0}/mo (negative = rebate)" } },
            { "unit_effective", new[] { "현재 실제 구성 (유지비 부족 시 보병으로 다운그레이드): {0}", "Current effective mix (downgrades to infantry if unpaid): {0}" } },
            { "cavalry_discount_note", new[] { "서량/북방 수도: 기병 유지비 30% 할인 적용 중", "Western/northern capital: 30% cavalry upkeep discount active" } },
            { "security", new[] { "치안", "Security" } },
            { "training", new[] { "훈련", "Training" } },
            { "water_damage", new[] { "재해 피해", "Disaster damage" } },
            { "stamina", new[] { "기력", "Stamina" } },
            { "illness_healthy", new[] { "건강", "Healthy" } },
            { "illness_light", new[] { "가벼운 병", "Lightly ill" } },
            { "illness_severe", new[] { "심한 병", "Severely ill" } },
            { "stat_penalty", new[] { "영구 능력치 하락 -{0}", "Permanent stat loss -{0}" } },
            { "scout_info", new[] { "정탐 정보: 치안 {0} · 훈련 {1} · 재해 피해 {2}", "Scout intel: security {0} · training {1} · disaster damage {2}" } },
            { "log_bandits", new[] { "{0}에 도적이 침입해 자금 {1}, 병력 {2}을(를) 수탈했습니다!", "Bandits raided {0}, plundering {1} gold and {2} troops!" } },
            { "log_disaster", new[] { "{0}에 재해 발생! 피해도 {1} (수입 감소, 치수로 복구)", "Disaster in {0}! Damage {1} (income reduced; waterworks speed recovery)" } },
            { "alert_illness_light", new[] { "{0}이(가) 과로로 가벼운 병에 걸렸습니다.", "{0} fell lightly ill from overwork." } },
            { "alert_illness_severe", new[] { "{0}의 병이 심해졌습니다. 무리하면 위험합니다.", "{0}'s illness worsened. Further overwork is dangerous." } },
            { "alert_stat_loss", new[] { "{0}이(가) 과로로 영구 능력치 하락을 입었습니다.", "{0} suffered permanent stat loss from overwork." } },
            { "log_illness_death", new[] { "{0}이(가) 심한 병 상태에서 패전해 세상을 떠났습니다.", "{0} died after losing a battle while severely ill." } },
            { "log_duel", new[] { "{0}와(과) {1}의 일기토! {2}이(가) 우세했습니다.", "Duel between {0} and {1}! {2} gained the upper hand." } },
            { "siege_ladder", new[] { "{0}라운드에 성벽 사다리 설치!", "Wall ladders raised in round {0}!" } },
            { "siege_wall_fire", new[] { "성벽 위 화살·돌로 공격 병력 {0} 희생", "{0} attackers lost to arrows and stones from the wall" } },
            { "log_siege_detail", new[] { "{0} 공성: {1}", "Siege of {0}: {1}" } },
            { "siege_wall_shelter", new[] { "장수와 근위 기마병 {0}은(는) 성벽 아래 사각지대에서 보호받음", "The general and {0} guard cavalry sheltered in the dead ground below the wall" } },
            { "siege_cavalry_waiting", new[] { "근위 외 기마병 {0}은(는) 후방에서 대기", "{0} cavalry waited in the rear" } },
            { "siege_wall_breach", new[] { "{0}라운드에 투석거가 성벽을 허물어 돌입!", "Catapults breached the wall in round {0}!" } },
            { "siege_ram_burned", new[] { "{0}라운드에 화염화살로 충차에 불이 붙어 무력화!", "Fire arrows set the ram ablaze in round {0}!" } },
            { "siege_catapult_crew", new[] { "투석거 운용 병력 {0} 희생", "{0} catapult crew lost" } },
            { "warship_ratio_row", new[] { "전투용 배 비율 {0}% (궁병 고지 사격 강화)", "Warship share {0}% (archer high-ground fire)" } },
            { "warship_due", new[] { "전투용 배 유지비 프리미엄 예상: 월 {0} (실제 비율 {1}%)", "Warship upkeep premium estimate: {0}/mo (effective share {1}%)" } },
            { "naval_discount_note", new[] { "수군 세력: 전투용 배 유지비 40% 할인", "Naval faction: 40% warship upkeep discount" } },
            { "naval_battle", new[] { "수전(배 위 전투)!", "Naval battle on deck!" } },
            { "naval_bridge", new[] { "{0}라운드에 다리가 놓여 공선전 돌입!", "Boarding bridge laid in round {0}!" } },
            { "naval_no_bridge", new[] { "다리가 닿기 전에 결판", "Decided before the bridge connected" } },
            { "naval_archer_fire", new[] { "궁병 고지 사격으로 양측 {0} 희생", "{0} lost to archer high-ground fire" } },
            { "naval_cavalry_waiting", new[] { "기마병 {0}은(는) 배 위에서 대기", "{0} cavalry waited aboard ship" } },
            { "naval_ship_burned", new[] { "{0}라운드에 화염화살로 배가 불붙어 충원 지연!", "Fire arrows set a ship ablaze in round {0}; reinforcements delayed!" } },
            { "naval_flagship", new[] { "{0}라운드에 대장선까지 밀림", "Pushed back to the flagship in round {0}" } },
            { "damage_causes", new[] { "피해 원인: 화살 명중 {0}(사망 {1}, 스침 생존 {2}) · 육탄전 사망 {3} · 장수 화살 명중 {4}회", "Damage causes: arrow hits {0} (deaths {1}, grazes survived {2}) · melee deaths {3} · general arrow hits {4}" } },
            { "log_naval_detail", new[] { "{0} 수전: {1}", "Naval battle at {0}: {1}" } },
            { "siege_ram_fire_attempts", new[] { "화염화살 {0}회 시도(기력 {1} 소모)", "{0} fire-arrow volleys (stamina {1} spent)" } },
            { "log_duel_refused", new[] { "{0}의 일기토 요청을 {1}이(가) 거절했습니다. (사기 하락)", "{1} refused {0}'s duel challenge. (morale down)" } },
            { "battle_choose_title", new[] { "전투 방식 선택", "Choose battle mode" } },
            { "battle_auto", new[] { "자동전투 (오토)", "Auto battle" } },
            { "battle_manual", new[] { "직접 지휘 (와룡전식)", "Command manually" } },
            { "battle_manual_hint", new[] { "부대 진형/돌격 지휘 · 일기토 · 후퇴전까지 직접 조작", "Squad orders, duels and retreat battles under your control" } },
            { "manual_battle_detail", new[] { "직접 지휘한 전투", "Manually commanded battle" } },
            { "manual_duel_detail", new[] { "일기토에서 {0} 우세", "{0} prevailed in the duel" } },
            { "manual_retreat_escaped", new[] { "후퇴 장수가 퇴각에 성공", "The retreating general escaped" } },
            { "manual_retreat_caught", new[] { "후퇴 장수가 붙잡히거나 쓰러짐", "The retreating general was caught or fell" } },
            { "log_manual_detail", new[] { "{0} 전투: {1}", "Battle at {0}: {1}" } },
            { "bs_title", new[] { "전투 — {0}", "Battle — {0}" } },
            { "bs_select_all", new[] { "전체 부대", "All squads" } },
            { "bs_formation", new[] { "진형 유지", "Hold formation" } },
            { "bs_charge", new[] { "돌격", "Charge" } },
            { "bs_duel_challenge", new[] { "일기토 요청", "Challenge to duel" } },
            { "bs_duel_refused", new[] { "{0}이(가) 일기토를 거절했습니다. 사기 하락!", "{0} refused the duel. Morale down!" } },
            { "bs_duel_start", new[] { "일기토! {0} 대 {1}", "Duel! {0} vs {1}" } },
            { "bs_formation_speed", new[] { "통솔 진형 속도: 공격 통솔 {0} (속도 {1}%) · 수비 통솔 {2} (속도 {3}%) — 통솔이 높을수록 충원 도착과 진형 전환이 빠릅니다", "Leadership formation speed: attacker {0} ({1}%) · defender {2} ({3}%) — higher leadership means faster reinforcements and formation changes" } },
            { "bs_formation_short", new[] { "통솔 {0}·진형 {1}%", "Leadership {0} · formation {1}%" } },
            { "formation_speed_detail", new[] { "진형 완성 속도 공격 {0}%({1}라운드) · 수비 {2}%({3}라운드)", "Formation speed attacker {0}% ({1} rounds) · defender {2}% ({3} rounds)" } },
            { "bs_reinforce", new[] { "보충병 충원 중 (진형 갖추기 전 취약)", "Reinforcements arriving (vulnerable before forming up)" } },
            { "bs_reinforce_cut", new[] { "수비 보충병이 끊기고 있습니다! 진형 붕괴", "Defender reinforcements are being cut off! Formation broken" } },
            { "bs_retreat_start", new[] { "후퇴전! {0}이(가) 퇴각로를 향해 물러납니다", "Retreat battle! {0} falls back toward the escape route" } },
            { "bs_retreat_escape", new[] { "퇴각 성공!", "Escape successful!" } },
            { "bs_retreat_caught", new[] { "퇴각 실패 — 사로잡히거나 쓰러졌습니다", "Escape failed — captured or fallen" } },
            { "bs_hand", new[] { "손", "Hand" } },
            { "bs_foot", new[] { "발", "Foot" } },
            { "bs_jump", new[] { "점프", "Jump" } },
                        { "bs_special", new[] { "필살기", "Special" } },
            { "bs_auto_toggle", new[] { "오토", "Auto" } },
            { "bs_grabbed", new[] { "{0}이(가) {1}을(를) 잡았습니다! 방향+공격으로 던지기", "{0} grabs {1}! Direction + attack to throw" } },
            { "bs_grab_escape", new[] { "{0}이(가) 뿌리치고 빠져나갔습니다!", "{0} breaks free!" } },
            { "bs_grab_struggle", new[] { "몸부림치는 중!", "Struggling to break free!" } },
            { "bs_grab_success", new[] { "{0}이(가) {1}을(를) 잡아 던졌습니다!", "{0} grabs and throws {1}!" } },
            { "bs_grab_fail", new[] { "{0}이(가) 잡기를 뿌리쳤습니다!", "{0} shakes off the grab!" } },
            { "bs_throw_hit", new[] { "던져진 장수가 병졸 {0}명을 덮쳤습니다!", "The thrown officer crashes into {0} soldiers!" } },
            { "bs_throw_land", new[] { "{0}이(가) 떨어져 다쳤습니다", "{0} hits the ground hard" } },
            { "bs_mantou", new[] { "만두 회복!", "Mantou break — recovering!" } },
            { "bs_arrow_deflect", new[] { "화살 튕겨내기!", "Arrow deflected!" } },
            { "bs_parry_success", new[] { "흘리기 성공! 반격!", "Parried! Counter!" } },
            { "bs_parry_wrong", new[] { "흘리기 실패 — 종류가 틀렸습니다!", "Parry failed — wrong kind!" } },
            { "bs_duel_controls", new[] { "이동 ←→/AD · 손 J · 발 K · 점프 Space · 필살기 J+K · 흘리기: 손은 손, 발은 발로 · 잡기: 정면 접근은 상대가 공격모션으로 전환해 거의 안 됨 — 공격 후 틈·경직·만두·후방에서 붙으면 자동, 방향+공격으로 던지기", "Move ←→/AD · Hand J · Foot K · Jump Space · Special J+K · Parry: Hand vs hand, Foot vs foot · Grab: frontal approach triggers the foe attack stance and rarely works — close in after an attack, while staggered/eating, or from behind to auto-grab, direction + attack to throw" } },
            { "bs_squad_controls", new[] { "부대 클릭 선택 · 전체 부대 버튼 · 진형/돌격 명령", "Click squads to select · All squads button · Formation/Charge orders" } },
            { "bs_retreat_controls", new[] { "퇴각로(좌측 끝)까지 이동 · 뒤 화살은 방향 반대로 손 공격해 튕겨내기", "Reach the escape route (far left) · deflect rear arrows by attacking toward them" } },
            { "bs_speed", new[] { "배속", "Speed" } },
            { "bs_finish", new[] { "전투 종료", "End battle" } },

            // ----- 이벤트 로그 / 결과 문장 -----
            { "log_scenario_start", new[] { "{0}년 {1} 시나리오 시작", "The {1} scenario begins in {0}." } },
            { "log_move", new[] { "{0} 부대가 {1}에서 {2}로 이동 (병력 {3})", "{0} forces move from {1} to {2} (troops {3})" } },
            { "log_allied_block", new[] { "{0}와(과)는 동맹 중이라 공격할 수 없습니다.", "You are allied with {0} and cannot attack them." } },
            { "log_capture", new[] { "{0}이(가) {1} 점령! (공격 잔존 {2}, 수비 손실 {3})", "{0} captures {1}! (attackers remaining {2}, defender losses {3})" } },
            { "log_attack_fail", new[] { "{0}의 {1} 공격 실패 (공격 손실 {2}, 수비 잔존 {3})", "{0}'s attack on {1} fails (attacker losses {2}, defenders remaining {3})" } },
            { "log_prisoner", new[] { "{0}이(가) {1}의 포로가 되었습니다.", "{0} has been captured by {1}." } },
            { "alert_prisoner_decide", new[] { " 처우를 정해주세요.", " Decide their fate." } },
            { "reason_prisoner", new[] { "{0} 포로", "the capture of {0}" } },
            { "reason_death", new[] { "{0} 사망", "the death of {0}" } },
            { "log_prisoner_join", new[] { "{0}이(가) {1}에 귀순했습니다.", "{0} has defected to {1}." } },
            { "log_prisoner_released_free", new[] { "{0}이(가) 석방되어 재야로 돌아갔습니다.", "{0} was released and became unaffiliated." } },
            { "log_prisoner_join_player", new[] { "{0}이(가) 귀순해 {1}의 장수가 되었습니다!", "{0} has defected and joined {1}!" } },
            { "log_prisoner_refused", new[] { "{0}이(가) 귀순을 거부해 석방했습니다.", "{0} refused to defect and was released." } },
            { "log_prisoner_released", new[] { "{0}을(를) 석방했습니다.", "Released {0}." } },
            { "result_faction_destroyed", new[] { "{0} 세력이 멸망했습니다.", "The {0} faction has fallen." } },
            { "result_unified", new[] { "천하를 통일했습니다!", "You have unified the realm!" } },
            { "result_victory_ratio", new[] { "천하의 {0}% 이상을 차지해 승리했습니다!", "You control over {0}% of the realm and win!" } },
            { "result_rival_dominant", new[] { "{0} 세력이 천하를 장악했습니다.", "The {0} faction has seized control of the realm." } },
            { "elapsed", new[] { "{0}년 {1}개월", "{0} years {1} months" } },
            { "relation_allied", new[] { "동맹", "Allied" } },
            { "relation_friendly", new[] { "우호", "Friendly" } },
            { "relation_hostile", new[] { "적대", "Hostile" } },
            { "relation_neutral", new[] { "중립", "Neutral" } },
            { "log_gift", new[] { "{0}이(가) {1}에 선물을 보내 우호도가 올랐습니다. (현재 {2})", "{0} sent a gift to {1}; relations improved. (now {2})" } },
            { "log_alliance_rejected_low", new[] { "{0}이(가) 동맹 제안을 거절했습니다. (우호도 부족)", "{0} rejected the alliance proposal. (relations too low)" } },
            { "log_alliance_formed", new[] { "{0}와(과) {1}이(가) 동맹을 맺었습니다!", "{0} and {1} have formed an alliance!" } },
            { "log_alliance_rejected", new[] { "{0}이(가) 동맹 제안을 거절했습니다.", "{0} rejected the alliance proposal." } },
            { "log_alliance_broken", new[] { "{0}이(가) {1}와(과)의 동맹을 파기했습니다.", "{0} broke the alliance with {1}." } },
            { "log_recruited", new[] { "{0}이(가) {1}에 등용되었습니다! ({2} 배치)", "{0} has joined {1}! (stationed in {2})" } },
            { "log_recruit_fail", new[] { "{0} 등용에 실패했습니다. (자금 {1} 지출)", "Failed to recruit {0}. (spent {1} gold)" } },
            { "log_reward", new[] { "{0}에게 포상했습니다. (충성도 {1})", "Rewarded {0}. (loyalty {1})" } },
            { "log_officer_moved", new[] { "{0}을(를) {1}로 이동시켰습니다.", "Moved {0} to {1}." } },
            { "log_defected", new[] { "{0}이(가) {1}을(를) 떠나 재야로 돌아갔습니다. (충성도 저하)", "{0} left {1} and became unaffiliated. (low loyalty)" } },
            { "log_died", new[] { "{0}이(가) 세상을 떠났습니다.", "{0} has passed away." } },
            { "log_died_age", new[] { " (향년 {0}세)", " (aged {0})" } },
            { "log_no_successor", new[] { "{0}으로 {1}에 후계자가 없어 세력이 무너졌습니다.", "After {0}, {1} had no successor and collapsed." } },
            { "log_succession", new[] { "{0}으로 {1}이(가) {2}의 새 군주가 되었습니다.", "After {0}, {1} became the new ruler of {2}." } },
            { "cmd_generic", new[] { "명령", "Command" } },
            { "executor_official", new[] { "관리", "Official" } },
            { "log_cmd_develop", new[] { "{0} 개발 ({1}): 개발도 {2}", "{0} developed ({1}): development {2}" } },
            { "log_cmd_conscript", new[] { "{0} 징병 ({1}): 병력 {2}", "{0} conscription ({1}): troops {2}" } },
            { "log_cmd_pacify", new[] { "{0} 민심 안정 ({1}): 민심 {2}", "{0} pacified ({1}): morale {2}" } },
            { "log_cmd_search_none", new[] { "{0} 수색 ({1}): 인재를 찾지 못했습니다.", "{0} search ({1}): no talent found." } },
            { "log_cmd_search_recruited", new[] { "{0} 수색 ({1}): {2}을(를) 발견해 등용했습니다!", "{0} search ({1}): found and recruited {2}!" } },
            { "log_cmd_search_failed", new[] { "{0} 수색 ({1}): {2}을(를) 만났으나 등용에 실패했습니다.", "{0} search ({1}): met {2} but failed to recruit them." } },
            { "log_turn_end", new[] { "턴 종료, {0} 시작", "Turn ended; {0} begins" } },
            { "log_saved", new[] { "슬롯 {0}에 저장했습니다.", "Saved to slot {0}." } },
            { "log_event", new[] { "[이벤트] {0}", "[Event] {0}" } },
            { "log_event_join", new[] { "{0}이(가) {1}에 합류했습니다!", "{0} has joined {1}!" } },
            { "event_title", new[] { "역사 이벤트", "Historical Event" } },
            { "log_loaded", new[] { "저장 데이터를 불러왔습니다. ({0})", "Loaded saved game. ({0})" } },
            { "slot_empty", new[] { "슬롯 {0} — 비어 있음", "Slot {0} — empty" } },
            { "slot_label", new[] { "슬롯 {0} — {1} · {2} · {3} ({4})", "Slot {0} — {1} · {2} · {3} ({4})" } },
            { "data_load_failed", new[] { "데이터를 불러오지 못했습니다.\n{0}", "Failed to load game data.\n{0}" } },
            { "data_parse_failed", new[] { "데이터 파싱 실패: {0}", "Failed to parse data: {0}" } },
            { "data_file_failed", new[] { "{0} 로드 실패 ({1}): {2}", "Failed to load {0} ({1}): {2}" } },
            // ----- 개간 미니게임 (팜류) -----
            { "farm_title", new[] { "개간 — {0} (개간수치 {1})", "Cultivation — {0} (cultivation {1})" } },
            { "farm_intro", new[] { "자동개간 구독이 켜져 있으면 미니게임 없이 자동으로 유지됩니다. 직접 하면 담당 정치 비례 자동 상한을 넘어 95까지 올리고 수확 보너스를 받습니다. 비용 {0}, 장수 기력 소모.", "With auto-cultivation subscribed, fields are maintained without this game. Playing manually can exceed the politics-scaled auto cap up to 95 and earn a harvest bonus. Cost {0}, officer stamina spent." } },
            { "farm_start", new[] { "농사 시작", "Start farming" } },
            { "farm_stage_till", new[] { "1단계 땅 고르기: 밭 칸을 눌러 {0}칸을 고르세요. 비옥한 땅일수록 적게 고르면 됩니다. ({1}/{0})", "Stage 1 Till: tap {0} field cells. Fertile land needs fewer. ({1}/{0})" } },
            { "farm_stage_seed", new[] { "2단계 씨앗 뿌리기: 고른 땅에 씨앗을 뿌리세요. ({1}/{0})", "Stage 2 Sow: sow seeds on tilled cells. ({1}/{0})" } },
            { "farm_stage_weed", new[] { "3단계 잡초 뽑기: 무성한 잡초를 뽑으세요. 방치한 땅일수록 많습니다. ({1}/{0})", "Stage 3 Weed: pull the weeds. Neglected land has more. ({1}/{0})" } },
            { "farm_stage_water", new[] { "4단계 물 주기: 씨앗 뿌린 칸에 물을 주세요. ({1}/{0})", "Stage 4 Water: water the sown cells. ({1}/{0})" } },
            { "farm_stage_grow", new[] { "벼가 자라고 있습니다...", "The rice is growing..." } },
            { "farm_stage_harvest", new[] { "수확 완료! 개간수치 {0} → {1}, 수확 보너스 자금 +{2}", "Harvest done! Cultivation {0} → {1}, harvest bonus +{2} gold" } },
            { "farm_time", new[] { "남은 시간 {0}초 · 행동 {1}회", "Time left {0}s · actions {1}" } },
            { "farm_quit", new[] { "그만하기 (부분 성과 적용)", "Stop (apply partial result)" } },
            { "farm_cell_rough", new[] { "거친 땅", "Rough" } },
            { "farm_cell_tilled", new[] { "고른 땅", "Tilled" } },
            { "farm_cell_seeded", new[] { "씨앗", "Seed" } },
            { "farm_cell_weed", new[] { "잡초", "Weed" } },
            { "farm_cell_watered", new[] { "물 댄 논", "Watered" } },
            { "farm_cell_sprout", new[] { "모", "Sprout" } },
            { "farm_cell_rice", new[] { "벼", "Rice" } },
            { "log_cmd_cultivate", new[] { "{0} 자동 개간 ({1}): 개간수치 {2} (자동 상한 담당 정치 비례)", "{0} auto-cultivation ({1}): cultivation {2} (cap scales with politics)" } },
            { "log_farm_result", new[] { "{0} 직접 개간 ({1}): 개간수치 {2} → {3}, 수확 보너스 자금 +{4}", "{0} manual cultivation ({1}): cultivation {2} → {3}, harvest bonus +{4} gold" } },
            // ----- 치안 타워디펜스 -----
            { "td_title", new[] { "치안 방어 — {0} (치안 {1})", "Security Defense — {0} (security {1})" } },
            { "td_intro", new[] { "자동 치안 구독 상한은 담당 장수 매력·무력·통솔에 비례합니다. 직접 방어하면 피해 없이 막을수록 치안이 크게 오르고 성과가 공적으로 쌓여 진급으로 이어집니다. 무력이 높을수록 배치 포인트와 방어 화력이 오르고, 능력치가 부족해도 장수 개인돈으로 배치 포인트와 강화를 사서 성과를 좋게 할 수 있습니다. 비용 {0}, 장수 기력 소모.", "Auto security cap scales with the assigned officer charm, might and leadership. Defending manually raises security far more when you take no damage, and results accumulate as merit toward promotion. Higher might grants more placement points and defense firepower; even with low stats, spend personal gold on extra points and upgrades. Cost {0}, officer stamina spent." } },
            { "td_place_hint", new[] { "방어건물을 고르고 빈 칸을 눌러 배치하세요. 도적은 왼쪽 길로 들어와 오른쪽 성문으로 갑니다.", "Pick a defense and tap an empty cell. Bandits follow the road from the left to the gate on the right." } },
            { "td_tower_soldier", new[] { "병사 주둔지 (2)", "Soldier post (2)" } },
            { "td_tower_arrow", new[] { "화살탑 (3)", "Arrow tower (3)" } },
            { "td_tower_watch", new[] { "감시탑 (2)", "Watchtower (2)" } },
            { "td_points", new[] { "배치 포인트 {0} · 개인돈 {1} (사용 {2})", "Placement points {0} · personal gold {1} (spent {2})" } },
            { "td_buy_point", new[] { "개인돈 30으로 포인트 +1", "Buy +1 point (30 personal gold)" } },
            { "td_buy_upgrade", new[] { "개인돈 50으로 전체 강화", "Upgrade all (50 personal gold)" } },
            { "td_start_wave", new[] { "도적 습격 시작", "Start bandit raid" } },
            { "td_wave", new[] { "웨이브 {0}/{1} · 처치 {2}/{3} · 성문 체력 {4}", "Wave {0}/{1} · defeated {2}/{3} · gate HP {4}" } },
            { "td_cell_road", new[] { "길", "Road" } },
            { "td_cell_gate", new[] { "성문", "Gate" } },
            { "td_cell_river", new[] { "강", "River" } },
            { "td_cell_mountain", new[] { "산", "Mountain" } },
            { "td_cell_soldier", new[] { "병사", "Soldiers" } },
            { "td_cell_arrow", new[] { "화살탑", "Arrow" } },
            { "td_cell_watch", new[] { "감시탑", "Watch" } },
            { "td_cell_bandit", new[] { "도적", "Bandit" } },
            { "td_result", new[] { "방어 종료: 치안 {0} → {1}, 공적 +{2}, 개인돈 사용 {3}", "Defense over: security {0} → {1}, merit +{2}, personal gold spent {3}" } },
            { "log_td_result", new[] { "{0} 치안 방어 ({1}): 치안 {2} → {3}, 공적 +{4}, 개인돈 사용 {5}", "{0} security defense ({1}): security {2} → {3}, merit +{4}, personal gold spent {5}" } },
            // ----- 정찰 / 첩자 / 핀볼 -----
            { "auto_spy", new[] { "자동 첩자 (성과 제한: 가끔 기본 정보만, 상위 정보는 수동 핀볼)", "Auto-spy (limited: occasional basic intel; deeper intel needs manual pinball)" } },
            { "scout_info_approx", new[] { "정탐 정보(대략): 병력 약 {0} · 치안 {1} · 훈련 {2} · 재해 피해 {3}", "Scout intel (approx): troops ~{0} · security {1} · training {2} · disaster {3}" } },
            { "intel_unknown_city", new[] { "도시 정보 미상 — 국경 인접 정탐이나 첩자 미션이 필요합니다.", "City intel unknown — needs border scouting or a spy mission." } },
            { "intel_title", new[] { "첩자 정보 보고서 (유효 기간 내)", "Spy intel reports (still valid)" } },
            { "intel_none", new[] { "유효한 정보 보고서가 없습니다. 적 도시에서 첩자 미션을 실행하세요.", "No valid intel reports. Run a spy mission from an enemy city." } },
            { "intel_row", new[] { "{0} 정보: {1} (유효 {2}개월)", "{0} intel: {1} (valid {2} months)" } },
            { "intel_level_1", new[] { "1단계 도시 정보", "Level 1 city intel" } },
            { "intel_level_2", new[] { "2단계 장수 위치", "Level 2 officer locations" } },
            { "intel_level_3", new[] { "3단계 동맹 정보", "Level 3 alliance intel" } },
            { "intel_level_4", new[] { "4단계 금/쌀 총량", "Level 4 gold/rice totals" } },
            { "intel_treasury", new[] { "  금 {0} · 쌀 {1} (획득 시점)", "  Gold {0} · rice {1} (at capture)" } },
            { "intel_alliances", new[] { "  동맹: {0}", "  Alliances: {0}" } },
            { "intel_officers", new[] { "  장수 위치: {0}", "  Officers: {0}" } },
            { "spy_mission_button", new[] { "첩자 미션 (핀볼)", "Spy mission (pinball)" } },
            { "spy_title", new[] { "첩자 미션 — {0} ({1})", "Spy Mission — {0} ({1})" } },
            { "spy_intro", new[] { "자동 첩자 구독은 기본 정보만 가끔 얻습니다. 직접 핀볼을 하면 많이 딸수록 정보 단계가 오릅니다(도시→장수 위치→동맹→금/쌀). 지력이 높을수록 공이 많고 배수가 큽니다. 올인하면 발각되어 잡힐 수 있습니다. 비용 {0}, 장수 기력 소모.", "Auto-spy only yields occasional basic intel. Manual pinball raises the intel level the more you score (city, officers, alliances, gold/rice). Higher intelligence means more balls and a bigger multiplier. Going all-in risks capture. Cost {0}, officer stamina spent." } },
            { "spy_info", new[] { "{0} · 지력 {1} · 개인돈 {2}\n공 {3}/{4} · 배수 x{5}\n점수 {6} · 현재 정보 {7}", "{0} · INT {1} · personal gold {2}\nBalls {3}/{4} · multiplier x{5}\nScore {6} · intel {7}" } },
            { "spy_level_none", new[] { "없음 (300점부터 1단계)", "none (level 1 from 300)" } },
            { "spy_pick_risk", new[] { "위험도를 고르고 공을 발사하세요. 플리퍼: ←/→ 또는 A/D, 버튼.", "Pick a risk level and launch. Flippers: arrows or A/D, or buttons." } },
            { "spy_risk_safe", new[] { "안전 (발각 위험 낮음)", "Safe (low detection risk)" } },
            { "spy_risk_bet", new[] { "베팅 (개인돈 30, 발각 위험 중간)", "Bet (30 personal gold, medium risk)" } },
            { "spy_risk_allin", new[] { "올인 (개인돈 최대 150, 배수 +1, 발각 위험 큼)", "All-in (up to 150 personal gold, +1 multiplier, high risk)" } },
            { "spy_risk_set", new[] { "위험도를 정했습니다. 공을 발사하세요.", "Risk set. Launch the ball." } },
            { "spy_allin_on", new[] { "올인! 개인돈 {0}을(를) 걸었습니다. 발각되면 잡힐 수 있습니다.", "All-in! Staked {0} personal gold. Detection means capture." } },
            { "spy_launch", new[] { "공 발사", "Launch ball" } },
            { "spy_collect", new[] { "정보 회수하고 종료", "Collect intel and finish" } },
            { "spy_flip_left", new[] { "◀ 왼쪽 플리퍼", "◀ Left flipper" } },
            { "spy_flip_right", new[] { "오른쪽 플리퍼 ▶", "Right flipper ▶" } },
            { "spy_ball_live", new[] { "공이 굴러갑니다. 범퍼를 맞히세요!", "Ball live. Hit the bumpers!" } },
            { "spy_bumper_hit", new[] { "{0} 명중 +{1}점 (누적 {2})", "{0} hit +{1} (total {2})" } },
            { "spy_ball_drained", new[] { "공을 잃었습니다. 남은 공 {0}개", "Ball drained. {0} balls left" } },
            { "spy_no_balls", new[] { "공이 없습니다. 정보를 회수하세요.", "No balls left. Collect the intel." } },
            { "spy_target_city", new[] { "도시", "City" } },
            { "spy_target_officers", new[] { "장수", "Officers" } },
            { "spy_target_alliance", new[] { "동맹", "Alliance" } },
            { "spy_target_treasury", new[] { "금/쌀", "Gold/Rice" } },
            { "spy_cannot", new[] { "첩자 미션 결과를 적용할 수 없습니다.", "Cannot apply the spy mission result." } },
            { "log_spy_success", new[] { "{0}의 첩자 미션 성공! {1} 정보 {2}점으로 {3} 획득", "{0}'s spy mission succeeded! {2} points for {1}: {3}" } },
            { "log_spy_none", new[] { "{0}의 첩자 미션은 {1}에서 {2}점에 그쳐 정보를 얻지 못했습니다.", "{0}'s spy mission in {1} scored {2} and gained no intel." } },
            { "log_spy_caught", new[] { "{0}이(가) {1}에서 첩자로 발각되어 간신히 도망쳤습니다. ({2}점)", "{0} was detected spying in {1} and barely escaped. ({2} points)" } },
            { "log_spy_caught_prisoner", new[] { "{0}이(가) {1}에서 첩자로 발각되어 포로가 되었습니다! ({2}점)", "{0} was caught spying in {1} and taken prisoner! ({2} points)" } },
            { "log_auto_spy", new[] { "[자동 첩자] {0}의 {1} 기본 정보를 입수했습니다.", "[Auto-spy] Basic intel on {1} of {0} acquired." } },
            { "log_auto_spy_caught", new[] { "[자동 첩자] {0}의 첩자가 {1}에서 발각됐습니다. 관계 악화.", "[Auto-spy] A spy of {0} was detected in {1}. Relations worsened." } },
            { "log_spy_leak", new[] { "{0}의 첩자가 우리 정보를 캐고 있다는 소문이 돕니다.", "Rumors say spies of {0} are probing our realm." } },
            // ----- 상업 룰렛 (지력 계열 도박) -----
            { "roulette_title", new[] { "{0} 상업 — 룰렛 (상업수치 {1})", "{0} Commerce — Roulette (commerce {1})" } },
            { "roulette_intro", new[] { "상업 발달은 확실한 도박입니다. 자동상업 구독 상한은 담당 지력에 비례하고, 직접 룰렛을 하면 상한 95와 큰 득실을 노릴 수 있습니다. 지력이 높을수록 유리한 칸이 많고 배당 배수가 큽니다. 명령 비용 {0}, 장수 기력 소모.", "Commerce is outright gambling. Auto-commerce cap scales with intelligence; manual roulette can reach 95 with big wins and losses. Higher intelligence means more favorable pockets and bigger payouts. Command cost {0}, officer stamina spent." } },
            { "roulette_info", new[] { "{0} · 지력 {1} · 유리한 칸 {2}/12 · 배당 x{3}\n남은 회전 {4} · 자금 순액 {5} · 개인돈 순액 {6}", "{0} · INT {1} · favorable pockets {2}/12 · payout x{3}\nSpins left {4} · faction net {5} · personal net {6}" } },
            { "roulette_pool_faction", new[] { "자금으로 베팅", "Bet faction gold" } },
            { "roulette_pool_personal", new[] { "개인돈으로 베팅", "Bet personal gold" } },
            { "roulette_bet", new[] { "베팅 {0}", "Bet {0}" } },
            { "roulette_allin", new[] { "올인!", "All-in!" } },
            { "roulette_spin", new[] { "룰렛 돌리기", "Spin the roulette" } },
            { "roulette_finish", new[] { "마치고 정산하기", "Finish and settle" } },
            { "roulette_preview_good", new[] { "지력 미리보기: 다음 칸은 유리해 보입니다.", "Intelligence preview: the next pocket looks favorable." } },
            { "roulette_preview_bad", new[] { "지력 미리보기: 다음 칸은 불리해 보입니다. 베팅을 줄이세요.", "Intelligence preview: the next pocket looks bad. Lower your bet." } },
            { "roulette_extra_spin", new[] { "지력이 높아 한 번 더 돌릴 수 있습니다!", "High intelligence grants an extra spin!" } },
            { "roulette_result_win", new[] { "{0}배 칸! 베팅 {1} → {2} 획득", "{0}x pocket! Bet {1} won {2}" } },
            { "roulette_result_lose", new[] { "꽝 칸. 베팅 {0}을(를) 잃었습니다.", "Blank pocket. Lost the {0} bet." } },
            { "roulette_result_half", new[] { "반환 칸. 베팅 {0} 중 {1}을(를) 돌려받았습니다.", "Half-back pocket. Recovered {1} of {0}." } },
            { "roulette_no_funds", new[] { "베팅할 돈이 부족합니다. 베팅을 줄이거나 마치고 정산하세요.", "Not enough gold to bet. Lower the bet or finish." } },
            { "roulette_cannot", new[] { "상업 룰렛 결과를 적용할 수 없습니다.", "Cannot apply the commerce roulette result." } },
            { "log_cmd_commerce", new[] { "{0} 자동 상업 ({1}): 상업수치 {2} (자동 상한 담당 지력 비례)", "{0} auto-commerce ({1}): commerce {2} (cap scales with intelligence)" } },
            { "log_roulette_result", new[] { "{0} 상업 룰렛 ({1}): 상업수치 {2} → {3}, 베팅 순액 {4}", "{0} commerce roulette ({1}): commerce {2} → {3}, betting net {4}" } },
            // ----- 전투 결과 / 패널 문장 -----
            { "battle_title", new[] { "{0} 전투 — {1}", "Battle of {0} — {1}" } },
            { "attack_success", new[] { "공격 성공!", "Attack succeeded!" } },
            { "attack_failed", new[] { "공격 실패", "Attack failed" } },
            { "attacker_side", new[] { "공격", "Attacker" } },
            { "defender_side", new[] { "수비", "Defender" } },
            { "confirm", new[] { "확인", "OK" } },
            { "no_officer_suffix", new[] { "{0} (장수 없음)", "{0} (no officer)" } },
            { "success_chance", new[] { "(성공 {0}%)", "(success {0}%)" } },
            { "recruit_row_suffix", new[] { " · 비용 {0} · 성공 {1}%", " · cost {0} · success {1}%" } },
            { "not_enough_gold", new[] { "자금이 부족합니다.", "Not enough gold." } },
            { "no_free_officers", new[] { "등용 가능한 재야 장수가 없습니다.", "No unaffiliated officers available to recruit." } },
            { "diplomacy_row", new[] { "{0} · 도시 {1}개 · 관계 {2} ({3})", "{0} · {1} cities · relations {2} ({3})" } },
            { "gift_button", new[] { "  선물 보내기 (자금 {0}, 우호도 +15)", "  Send gift ({0} gold, relations +15)" } },
            { "break_alliance_button", new[] { "  동맹 파기 (우호도 -30)", "  Break alliance (relations -30)" } },
            { "propose_alliance_button", new[] { "  동맹 제안 (우호도 40 이상 필요)", "  Propose alliance (requires relations 40+)" } },
            { "diplomacy_kind_alliance", new[] { "동맹", "alliance" } },
            { "diplomacy_kind_nonaggression", new[] { "불가침", "non-aggression" } },
            { "diplomacy_kind_peace", new[] { "강화", "peace" } },
            { "log_diplomacy_success", new[] { "{0}와(과) {1}의 {2}이(가) 성립했습니다! (성공률 {3}%)", "{0} and {1} agreed to {2}! ({3}% chance)" } },
            { "log_diplomacy_rejected", new[] { "{0}이(가) {1} 제안을 거절했습니다. (성공률 {2}%)", "{0} rejected the {1} proposal. ({2}% chance)" } },
            { "log_nonaggression_broken", new[] { "{0}이(가) {1}와의 불가침을 파기하고 공격했습니다!", "{0} broke non-aggression with {1} and attacked!" } },
            { "log_multifront_warning", new[] { "{0}은(는) {1}개 세력과 동시에 전쟁 중입니다. 다면전 위험!", "{0} is now at war with {1} factions. Multi-front risk!" } },
            { "alert_multifront", new[] { "다면전 압박: {0}개 세력과 동시 전쟁 중이라 민심이 흔들립니다. 군사 지력이 높으면 막을 수 있습니다.", "Multi-front strain: war with {0} factions hurts morale. A brilliant strategist can prevent this." } },
            { "diplomacy_blocked_invalid", new[] { "{0}에게는 외교 제안을 할 수 없습니다.", "Cannot make a diplomacy proposal to {0}." } },
            { "diplomacy_blocked_allied", new[] { "{0}와(과)는 이미 동맹입니다.", "Already allied with {0}." } },
            { "diplomacy_blocked_war", new[] { "{0}와(과) 전쟁 중이라 동맹을 제안할 수 없습니다. 먼저 강화하세요.", "At war with {0}; make peace before proposing an alliance." } },
            { "diplomacy_blocked_war_peace", new[] { "{0}와(과) 전쟁 중입니다. 불가침 대신 강화를 제안하세요.", "At war with {0}; propose peace instead of non-aggression." } },
            { "diplomacy_blocked_covered", new[] { "{0}와(과)는 이미 동맹/불가침으로 안전합니다.", "Already covered by alliance/non-aggression with {0}." } },
            { "diplomacy_blocked_no_war", new[] { "{0}와(과) 전쟁 중이 아니라 강화할 필요가 없습니다.", "Not at war with {0}; no peace needed." } },
            { "diplomacy_blocked_relation", new[] { "{0}와의 관계가 부족합니다. (필요 {1}, 현재 {2}) 선물·공통의 적·불가침으로 상황을 개선하세요.", "Relations with {0} are too low. (need {1}, now {2}) Improve the situation with gifts, a common enemy, or non-aggression." } },
            { "diplomacy_blocked_cooldown", new[] { "{0}에게 최근 같은 제안을 했습니다. 몇 달 뒤 다시 시도하세요.", "Recently proposed the same to {0}. Try again in a few months." } },
            { "strategist_title", new[] { "군사/모사 등록", "Strategist / Advisors" } },
            { "strategist_none", new[] { "없음", "none" } },
            { "strategist_row", new[] { "군사: {0} · 모사: {1} · 종합 점수 {2} · 자동 상한 보정 +{3}", "Strategist: {0} · Advisors: {1} · score {2} · auto cap bonus +{3}" } },
            { "strategist_recommend", new[] { "추천 군사: {0} (지력 {1})", "Recommended strategist: {0} (INT {1})" } },
            { "strategist_button", new[] { "  군사 등록: {0} (눌러서 변경)", "  Strategist: {0} (tap to change)" } },
            { "advisor_button", new[] { "  {0} 모사 {1} (지력 {2} · 공적 {3})", "  {0} Advisor {1} (INT {2} · merit {3})" } },
            { "advisor_note", new[] { "지력 높은 군사를 등록하면 자동구독 상한·정탐/첩자 성과·외교 성공률·상황 관리 제안이 좋아져 군주가 편해집니다. 모사는 최대 3명까지 보탭니다. 군사가 전투 출정·병·포로 등으로 부재중이면 모사 중 공적이 가장 높은 사람이 대행합니다(능력치가 아니라 공적순). 능력치 높은 사람을 쓰기 위해 공적만 있고 능력치 낮은 모사를 방출하면 FA 시장으로 풀립니다. 방출된 장수는 원한 세력에는 가지 않거나 불리하고, 적대 세력에는 유리하게 영입됩니다.", "Registering a brilliant strategist raises auto caps, scout/spy results, diplomacy chances, and advice quality. Up to 3 advisors add support. If the strategist is away (battle, illness, capture), the advisor with the highest merit acts in their place, by merit rather than ability. Expelling a high-merit but low-ability advisor releases them to the free-agent market so a more able officer can serve. They refuse or disfavor their grudge faction and favor its enemies." } },
            { "strategist_acting_row", new[] { "군사 {0} 부재({1}): 모사 {2}(공적 {3} · 지력 {4})이(가) 공적순으로 대행 중", "Strategist {0} absent ({1}): advisor {2} (merit {3} · INT {4}) is acting by merit order" } },
            { "strategist_absent_row", new[] { "군사 {0} 부재({1}): 대행할 모사가 없습니다", "Strategist {0} absent ({1}): no advisor can act" } },
            { "absence_battle", new[] { "전투 출정", "away in battle" } },
            { "absence_away", new[] { "부재중", "away" } },
            { "absence_illness_light", new[] { "가벼운 병", "light illness" } },
            { "absence_illness_severe", new[] { "심한 병", "severe illness" } },
            { "absence_prisoner", new[] { "포로", "captured" } },
            { "absence_dead", new[] { "사망", "dead" } },
            { "absence_left", new[] { "소속 이탈", "left the faction" } },
            { "absence_exhausted", new[] { "기력 고갈", "exhausted" } },
            { "expel_strategist_button", new[] { "  군사 {0} 방출 (FA 시장으로 풀림)", "  Expel strategist {0} (released to FA market)" } },
            { "expel_advisor_button", new[] { "  모사 {0} 방출 (지력 {1} · 공적 {2}, FA 시장으로 풀림)", "  Expel advisor {0} (INT {1} · merit {2}, released to FA market)" } },
            { "log_advisor_expelled_fa", new[] { "{0}이(가) {1}에서 방출되어 FA 시장에 나왔습니다. 원한 세력에는 가지 않거나 불리하고, 적대 세력에는 유리하게 영입됩니다.", "{0} was expelled from {1} and entered the free-agent market, refusing or disfavoring their grudge faction and favoring its enemies." } },
            { "fa_market_title", new[] { "FA 시장 (방출된 장수)", "Free-Agent Market (expelled officers)" } },
            { "fa_market_note", new[] { "방출된 장수는 원한 세력에는 가지 않거나 불리하고, 원한 대상과 적대적인 세력에는 싸고 유리하게 영입됩니다.", "Expelled officers refuse or disfavor their grudge faction, and sign cheaply and willingly with its enemies." } },
            { "fa_row", new[] { "FA {0} {1} · 공적 {2} · 원한 대상 {3} · 영입비 {4} · {5}", "FA {0} {1} · merit {2} · grudge vs {3} · signing cost {4} · {5}" } },
            { "fa_available", new[] { "영입 가능 (성공률 {0}%)", "available ({0}% chance)" } },
            { "fa_unavailable_grudge", new[] { "영입 불가 (원한)", "unavailable (grudge)" } },
            { "free_officers_title", new[] { "재야 장수", "Free officers" } },
            { "log_fa_signed", new[] { "FA {0}이(가) {1}와(과) 영입 계약했습니다. (영입비 {2})", "Free agent {0} signed with {1}. (signing cost {2})" } },
            { "log_fa_refused_grudge", new[] { "{0}은(는) 원한 때문에 {1}의 영입 제안을 거절했습니다.", "{0} refused {1} out of grudge." } },
            { "advisor_placement_button", new[] { "  군사 제안 적용: 담당관 배치 최적화", "  Apply strategist advice: optimize auto-officer placement" } },
            { "log_advisor_placement", new[] { "{0} 군사의 제안으로 담당관 배치 {1}건을 최적화했습니다.", "{0} strategist optimized {1} auto-officer placements." } },
            { "diplomacy_situation", new[] { "외교 상황: 전쟁 {0}개 · 적대 국경 {1}개 · 다면전 위험도 {2}", "Situation: {0} wars · {1} hostile borders · multi-front risk {2}" } },
            { "diplomacy_multifront_warn", new[] { "⚠ 다면전 위험: 적을 늘리지 말고 하나의 전쟁에 집중하세요. 다른 국경은 불가침/선물로 안정시키세요.", "⚠ Multi-front risk: do not make more enemies; focus on one war and secure other borders." } },
            { "advisor_recommendations", new[] { "군사 제안", "Strategist advice" } },
            { "advisor_reason_peace_multifront", new[] { "다면전 해소: 약한 상대와 강화해 전선을 줄이세요", "End multi-front war: make peace with the weaker foe" } },
            { "advisor_reason_common_enemy", new[] { "공통의 적이 있어 동맹이 성립하기 쉽습니다", "Common enemy makes an alliance likely" } },
            { "advisor_reason_secure_border", new[] { "전쟁 중 다른 국경을 불가침으로 안정시키세요", "Secure this border with non-aggression while at war" } },
            { "advisor_reason_gift_hostile", new[] { "적대 국경 호감 관리: 선물로 상황을 개선하세요", "Manage hostile border: improve the situation with a gift" } },
            { "advisor_reason_alliance_friendly", new[] { "우호 세력과 동맹해 적 수를 줄이세요", "Ally with a friendly faction to reduce enemies" } },
            { "recommendation_row", new[] { "제안: {0}에게 {1} ({2}) · 성공률 {3}%", "Advice: {1} with {0} ({2}) · {3}% chance" } },
            { "recommendation_gift", new[] { "선물", "gift" } },
            { "diplomacy_state_war", new[] { "[전쟁 중]", " [at war]" } },
            { "diplomacy_state_nonaggression", new[] { "[불가침 {0}개월]", " [non-aggression {0} mo]" } },
            { "diplomacy_threat_row", new[] { "  위협도 {0} · 호의 누적 {1}", "  Threat {0} · goodwill {1}" } },
            { "diplomacy_factors", new[] { "  {0} 성공률 {1}% = 기본 {2} + 관계 {3} + 사신 {4} + 군사 {5} + 공통의적 {6} + 상대다면전 {7} + 내다면전 {8} + 호의 {9} + 국력 {10} + 국경 {11} + 신뢰 {12} + 갈등 {13}", "  {0} chance {1}% = base {2} + relations {3} + envoy {4} + strategist {5} + common enemy {6} + their fronts {7} + our fronts {8} + goodwill {9} + power {10} + border {11} + trust {12} + conflict {13}" } },
            { "propose_nonaggression_button", new[] { "  불가침 제안 (12개월)", "  Propose non-aggression (12 months)" } },
            { "propose_peace_button", new[] { "  강화 제안", "  Propose peace" } },
            { "propose_alliance_button2", new[] { "  동맹 제안 (필요 관계 {0})", "  Propose alliance (needs relations {0})" } },
            { "result_duration", new[] { "소요 기간: {0} ({1}턴)", "Duration: {0} ({1} turns)" } },
            { "result_final", new[] { "최종 도시 {0}개 · 장수 {1}명 · 병력 {2}", "Final: {0} cities · {1} officers · {2} troops" } },
        };

        public static string Get(string key)
        {
            string[] pair;
            if (key == null || !Table.TryGetValue(key, out pair) ||
                pair == null || pair.Length == 0) return key ?? "";
            if (IsEnglish && pair.Length > 1) return pair[1];
            return pair[0];
        }

        /// <summary>{0}, {1} 자리표시자가 있는 문장 키를 채워 반환합니다.</summary>
        public static string F(string key, params object[] args)
        {
            try { return string.Format(Get(key), args); }
            catch (FormatException) { return Get(key); }
        }

        /// <summary>능력치 한 줄 요약 (통/무/지/정/매).</summary>
        public static string StatLine(Officer o)
        {
            if (o == null || o.stats == null) return "";
            return IsEnglish
                ? "LDR" + o.stats.leadership + " MIG" + o.stats.might +
                  " INT" + o.stats.intelligence + " POL" + o.stats.politics +
                  " CHA" + o.stats.charm
                : "통" + o.stats.leadership + " 무" + o.stats.might +
                  " 지" + o.stats.intelligence + " 정" + o.stats.politics +
                  " 매" + o.stats.charm;
        }

        public static string AgeText(int age)
        {
            return IsEnglish ? "Age " + age : age + "세";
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

        public static string Description(Scenario s)
        {
            if (s == null) return "";
            return IsEnglish && !string.IsNullOrEmpty(s.description_en)
                ? s.description_en : s.description_ko;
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
