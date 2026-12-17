using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>도시에서 수도로 향하는 조세 상인 행렬.</summary>
    public class TaxCaravan
    {
        public string Id = "";
        public string OriginCityId = "";
        public string CapitalCityId = "";
        public string FactionId = "";
        public int Gold;
        public int Rice;
        public int EscortTroops;
        public float Progress; // 0 출발 도시, 1 수도
        public string MerchantNameKo = "";
        public string MerchantNameEn = "";
        // 민간인 상인과 동행하는 가족: "" / wife / daughter
        public string FamilyKind = "";
        public string FamilyNameKo = "";
        public string FamilyNameEn = "";
        public int FaceSeed;
        // 동행 가족 능력치(초상화와 함께 표시)
        public int FamilyCharm;
        public int FamilyIntelligence;
        public int FamilyPolitics;
        public int FamilyHousekeeping;
    }

    public class TaxRaidResult
    {
        public TaxCaravan Caravan;
        public Officer Actor;
        public string ActorFactionId = "";
        public BattleResult Battle;
        public bool Won;
        public int PrivateBefore;
        public int PrivateAfter;
        public int GoldLoot;
        public int RiceLoot;
        public int AbsorbedPrivate; // 포로 호위 중 사병 흡수 수
        public bool Captured;
        public bool ArrestedOwn;
        public int ConfiscatedGold; // 순찰에게 져서 몰수당한 소지금
        public bool Imprisoned;     // 소지금이 없어 감옥 구속
        public int SentenceMonths;
        public int TrustDelta;
        public bool KillAll; // 목격자를 모두 죽이는 선택
        public bool Peaceful; // 평화상태 타국 행렬
        public string Message = "";
    }

    /// <summary>도시에서 민가와 상가를 오가는 일반 백성.</summary>
    public class CityCommoner
    {
        public string Id = "";
        public string CityId = "";
        public string FactionId = "";
        public bool Female;
        // merchant(상인) / citizen(시민). 도시 표시에서 토큰 색·
        // 배지·동선(상인: 상가↔시장, 시민: 민가↔상가)이 갈립니다.
        public string Role = "citizen";
        public bool IsMerchant { get { return Role == "merchant"; } }
        // 남녀 가상 포트레잇 풀(각 120종)에서 FaceSeed로 고정 선택.
        public string PortraitId
        {
            get
            {
                int n = ((FaceSeed % 120) + 120) % 120 + 1;
                return (Female ? "female_" : "male_") +
                    n.ToString("00");
            }
        }
        public string NameKo = "";
        public string NameEn = "";
        public string FamilyNameKo = "";
        public string FamilyNameEn = "";
        public int FaceSeed;
        public int Gold;
        public int GuardTroops; // 관청 거리 비례 순찰병 수
        public float OfficeDistance; // 관청 중심까지 거리(아레나 단위)
        public bool AtOffice;        // 관청 건물 앞 약탈인지
        public int Charm;
        public int Intelligence;
        public int Politics;
        public int Housekeeping;
        public float Phase; // 이동 위상 0~1
        public float Speed;
    }

    /// <summary>
    /// 조세 행렬 약탈. 각 도시는 매달 수도를 향해 금·쌀을 실은
    /// 상인 행렬을 보내고, 호위 병력은 운반량에 비례합니다.
    /// 플레이어 장수(군주 모드면 군주)의 사병만으로 실제 야전
    /// 전투를 치르며, 사병이 모두 소진되고 체력이 떨어지면
    /// 포로로 잡힐 수 있습니다. 자국·평화상태 타국 행렬을
    /// 약탈하면 신뢰도가 떨어지고, 적국(전쟁 중) 행렬은 하락이
    /// 없습니다. 승리 후 목격자를 모두 죽이는 선택을 하면
    /// 목격자가 없어 신뢰도는 떨어지지 않습니다(원한·관계는 별도).
    /// 상인은
    /// 민간인이며 아내/성인 딸이 동행한 경우 처우를 고를 수
    /// 있습니다(비노출 가문 관계 수치로만 기록).
    /// </summary>
    public static class TaxCaravanSystem
    {
        private static readonly string[] MerchantKo =
            { "왕복", "이흥", "장순", "조평", "손익", "주창", "오겸", "정량" };
        private static readonly string[] MerchantEn =
            { "Wang Fu", "Li Xing", "Zhang Shun", "Zhao Ping",
              "Sun Yi", "Zhou Chang", "Wu Qian", "Zheng Liang" };
        private static readonly string[] WomanKo =
            { "옥란", "수연", "명주", "채운", "은하", "지란", "소영", "연화" };
        private static readonly string[] WomanEn =
            { "Yulan", "Xiuyan", "Mingzhu", "Caiyun",
              "Yinhe", "Zhilan", "Xiaoying", "Lianhua" };
        private static readonly string[] SurnameKo =
            { "왕", "이", "장", "조", "손", "주", "오", "정",
              "한", "양", "서", "유" };
        private static readonly string[] SurnameEn =
            { "Wang", "Li", "Zhang", "Zhao", "Sun", "Zhou",
              "Wu", "Zheng", "Han", "Yang", "Xu", "Liu" };
        private static readonly string[] ManKo =
            { "복", "흥", "순", "평", "익", "창", "겸", "량",
              "덕", "재", "문", "무" };
        private static readonly string[] ManEn =
            { "Fu", "Xing", "Shun", "Ping", "Yi", "Chang",
              "Qian", "Liang", "De", "Cai", "Wen", "Wu" };

        private static int Hash(string s)
        {
            int h = 17;
            if (s != null)
                foreach (char c in s) h = h * 31 + c;
            return h & 0x7fffffff;
        }

        public static Officer RaidActor(GameState state)
        {
            if (state == null) return null;
            if (state.IsOfficerMode && state.PlayerOfficer != null)
                return state.PlayerOfficer;
            return state.RulerOf(state.PlayerFactionId);
        }

        /// <summary>상인 가족 동행 판정: 정해진 35% 고정.
        /// 아내/첩/성인 딸 중 하나가 동행합니다.</summary>
        private static void FillFamily(TaxCaravan caravan, int h)
        {
            if (caravan == null || h % 100 >= 35) return;
            int kind = (h / 100) % 3;
            caravan.FamilyKind = kind == 0 ? "wife"
                : kind == 1 ? "concubine" : "daughter";
            int wi = (h / 7) % WomanKo.Length;
            caravan.FamilyNameKo = WomanKo[wi];
            caravan.FamilyNameEn = WomanEn[wi];
            CommonWomanProfile profile =
                CommonWomanProfile.Roll(
                    new Random(caravan.FaceSeed));
            caravan.FamilyCharm = profile.Charm;
            caravan.FamilyIntelligence = profile.Intelligence;
            caravan.FamilyPolitics = profile.Politics;
            caravan.FamilyHousekeeping = profile.Housekeeping;
        }

        /// <summary>이번 달 지도에 떠 있는 행렬 목록(결정적 생성).</summary>
        public static List<TaxCaravan> ActiveCaravans(GameState state)
        {
            var list = new List<TaxCaravan>();
            if (state == null || state.Data == null) return list;
            foreach (CityState cs in state.Cities.Values)
            {
                if (cs == null || cs.Def == null ||
                    string.IsNullOrEmpty(cs.OwnerFactionId) ||
                    cs.OwnerFactionId == "Neutral") continue;
                FactionState f;
                if (!state.Factions.TryGetValue(cs.OwnerFactionId, out f) ||
                    !f.Alive || f.Def == null ||
                    string.IsNullOrEmpty(f.Def.capital_city_id) ||
                    f.Def.capital_city_id == cs.Id) continue;
                CityState cap;
                if (!state.Cities.TryGetValue(f.Def.capital_city_id, out cap) ||
                    cap.OwnerFactionId != cs.OwnerFactionId) continue;
                string id = cs.Id + "|" + cs.OwnerFactionId + "|" +
                            state.TurnCount;
                if (state.RaidedTaxCaravans.Contains(id)) continue;
                int h = Hash(id);
                int gold = Math.Max(20, cs.EffectiveIncome / 2 +
                    cs.Def.importance * 15);
                int rice = Math.Max(100, cs.Cultivation *
                    cs.Def.importance * 6);
                // 호위 병력은 운반하는 금·쌀 양에 비례
                int escort = 200 + gold * 2 + rice / 8 +
                    cs.Security * 2;
                var caravan = new TaxCaravan
                {
                    Id = id,
                    OriginCityId = cs.Id,
                    CapitalCityId = f.Def.capital_city_id,
                    FactionId = cs.OwnerFactionId,
                    Gold = gold,
                    Rice = rice,
                    EscortTroops = escort,
                    Progress = 0.08f + (h % 80) / 100f,
                    MerchantNameKo = MerchantKo[h % MerchantKo.Length],
                    MerchantNameEn = MerchantEn[h % MerchantEn.Length],
                    FaceSeed = h % 100000 + 1,
                };
                // 민간인 상인 가족 동행: 누구의 행렬이든, 누가
                // 약탈하든 정해진 35%입니다. 소국이 배우자를 더
                // 얻는 것은 약탈 행위를 더 자주 하기 때문입니다.
                FillFamily(caravan, h);
                list.Add(caravan);
            }
            return list;
        }

        /// <summary>플레이어 장수(군주 모드면 군주)가 사병만
        /// 투입해 행렬을 약탈합니다. 사병이 없으면 null.</summary>
        public static TaxRaidResult Raid(GameState state,
            TaxCaravan caravan, Random rng, bool killAll = false)
        {
            if (state == null) return null;
            return RaidForActor(state, caravan, RaidActor(state),
                state.PlayerFactionId, rng, killAll);
        }

        /// <summary>지정 장수가 사병만 투입해 행렬/상인단을
        /// 약탈합니다. AI 소국 장수의 월간 약탈 행위도 같은
        /// 전투·보상·신뢰도 규칙을 그대로 씁니다.</summary>
        public static TaxRaidResult RaidForActor(GameState state,
            TaxCaravan caravan, Officer actor, string actorFactionId,
            Random rng, bool killAll = false,
            bool commoner = false, BattleResult? presetBattle = null,
            int participatingPrivate = 0)
        {
            if (rng == null) rng = new Random();
            if (state == null || caravan == null || actor == null ||
                string.IsNullOrEmpty(actorFactionId))
                return null;
            int privates = OfficerLife.PrivateTroopsOf(state, actor.id);
            bool street=commoner && presetBattle.HasValue;
            if (privates <= 0 && !street) return null;
            if(!state.RaidedTaxCaravans.Add(caravan.Id) && street)return null;

            CityState origin;
            state.Cities.TryGetValue(caravan.OriginCityId, out origin);
            int security = origin != null ? origin.Security : 50;
            var merchant = new Officer
            {
                id = "tax_merchant_" + caravan.Id,
                name_ko = caravan.MerchantNameKo,
                name_en = caravan.MerchantNameEn,
                stats = new OfficerStats
                {
                    leadership = 35 + security / 3,
                    might = 30 + security / 4,
                    intelligence = 55,
                    politics = 60,
                    charm = 50,
                },
            };
            FactionState pf;
            state.Factions.TryGetValue(actorFactionId, out pf);
            float[] atkComp = pf != null ? pf.EffectiveUnitRatios : null;
            float[] defComp = { 0.65f, 0.25f, 0.1f, 0f, 0f, 0f, 0f };
            // 수동 일기토(도시 백성 약탈) 결과가 있으면 그 판정을
            // 그대로 쓰고, 없으면 자동 전투로 판정합니다. 수동
            // 화면에는 사병의 1/100만 참여하므로 손실을 원래
            // 사병 규모로 환산합니다.
            BattleResult battle = presetBattle ??
                BattleResolver.ResolveSiege(state,
                actor, privates, atkComp, 60f,
                merchant, caravan.EscortTroops, defComp, 50f,
                0f, 1, 30, rng,
                FireArrowMode.Auto, null, privates, 0);

            var result = new TaxRaidResult
            {
                Caravan = caravan,
                Actor = actor,
                ActorFactionId = actorFactionId,
                Battle = battle,
                Won = battle.AttackerWon,
                PrivateBefore = privates,
                PrivateAfter = street && participatingPrivate==0 ? privates : presetBattle != null &&
                        participatingPrivate > 0
                    ? Math.Max(0, privates - Math.Max(0,
                        participatingPrivate -
                        battle.AttackerRemaining) * 100)
                    : Math.Max(0, Math.Min(privates,
                        battle.AttackerRemaining)),
            };
            state.OfficerPrivateTroops[actor.id] = result.PrivateAfter;

            bool own = caravan.FactionId == actorFactionId;
            bool enemy = !own && caravan.FactionId != "Neutral" &&
                DiplomacyAdvisor.AtWar(state,
                    actorFactionId, caravan.FactionId);
            bool peaceful = !own && !enemy;
            bool witnessed=street && caravan.EscortTroops>0;
            bool penalize=own || (street?witnessed:peaceful);
            result.KillAll = killAll;
            result.Peaceful = peaceful;
            FactionState owner;
            state.Factions.TryGetValue(caravan.FactionId, out owner);

            if (result.Won)
            {
                // 상인단 포로 호위의 1/2을 정예 사병으로 흡수
                // (사병 상한까지). 금·쌀은 전량 몰수합니다.
                int cap = OfficerLife.PrivateTroopCap(state, actor);
                // 모두 죽이면 흡수할 포로 호위가 없습니다.
                result.AbsorbedPrivate = killAll || commoner ? 0
                    : Math.Max(0, Math.Min(
                        caravan.EscortTroops / 2,
                        cap - result.PrivateAfter));
                result.PrivateAfter += result.AbsorbedPrivate;
                state.OfficerPrivateTroops[actor.id] =
                    result.PrivateAfter;
                result.GoldLoot = caravan.Gold;
                result.RiceLoot = caravan.Rice;
                // 금은 약탈한 장수 개인돈으로, 쌀은 세력 비축으로
                state.AddPersonalGold(actor.id, caravan.Gold);
                if (pf != null) pf.RiceDelta += caravan.Rice / 10;
                if (owner != null)
                {
                    owner.Gold = Math.Max(0, owner.Gold - caravan.Gold);
                    owner.RiceDelta -= caravan.Rice / 10;
                }
                if (own || peaceful || witnessed)
                {
                    // 자국·평화상태 타국 약탈: 신뢰도 하락.
                    // 단, 목격자를 모두 죽이면 목격자가 없어
                    // 신뢰도는 떨어지지 않습니다(원한·관계는 별도).
                    if (!killAll && penalize)
                    {
                        result.TrustDelta = -8;
                        state.AddTrust(actor.id, -8);
                        Officer ruler =
                            state.RulerOf(actorFactionId);
                        if (ruler != null && ruler.id != actor.id)
                            state.AddTrust(ruler.id, -5);
                        if (pf != null)
                            pf.DiplomaticTrust = Math.Max(-100,
                                pf.DiplomaticTrust - 6);
                    }
                    if (own && origin != null)
                        origin.Morale = Math.Max(0, origin.Morale - 8);
                    if (commoner && !own && origin != null)
                        origin.Morale = Math.Max(0, origin.Morale - 6);
                    if(enemy)state.AddRelation(actorFactionId,caravan.FactionId,-10);
                    if (peaceful &&
                        caravan.FactionId != "Neutral")
                        state.AddRelation(actorFactionId,
                            caravan.FactionId, killAll ? -5 : -15);
                }
                else
                {
                    // 적국(전쟁 중) 행렬: 신뢰도 하락 없음, 관계만 악화
                    state.AddRelation(actorFactionId,
                        caravan.FactionId, -10);
                    if (commoner && origin != null)
                        origin.Morale = Math.Max(0, origin.Morale - 6);
                }
                if (killAll)
                {
                    // 목격자 전멸: 상인 호의 원한은 별도로 남습니다.
                    int gw;
                    state.MerchantGoodwill.TryGetValue(
                        caravan.FactionId, out gw);
                    state.MerchantGoodwill[caravan.FactionId] =
                        Math.Max(0, gw - 15);
                }
                result.Message = commoner
                    ? L.F("log_commoner_raid_win",
                        L.Name(actor),
                        L.IsEnglish ? caravan.FamilyNameEn
                                    : caravan.FamilyNameKo,
                        caravan.Gold,
                        result.PrivateBefore - result.PrivateAfter)
                    : L.F("log_tax_raid_win",
                    L.Name(actor), state.FactionName(caravan.FactionId),
                    caravan.Gold, caravan.Rice,
                    result.PrivateBefore -
                        (result.PrivateAfter - result.AbsorbedPrivate),
                    result.AbsorbedPrivate);
                if (killAll)
                    result.Message += " " +
                        L.Get("log_tax_raid_kill_all");
            }
            else
            {
                result.Message = commoner
                    ? L.F("log_commoner_raid_lose",
                        L.Name(actor),
                        result.PrivateBefore - result.PrivateAfter)
                    : L.F("log_tax_raid_lose",
                    L.Name(actor), state.FactionName(caravan.FactionId),
                    result.PrivateBefore - result.PrivateAfter);
                if (commoner && (!street || witnessed))
                {
                    // 순찰에게 지면 약탈 실패 + 소지금 전액 몰수.
                    // 소지금이 벌금(50)에 못 미치면 부족분 대신
                    // 그 도시 감옥에 구속됩니다(형기 3개월, 보석금·
                    // 형기 만료·탈옥이 해제 조건). 적국 도시면
                    // 적 감옥 무기한 구속이라 몸값/등용/해방으로만
                    // 풀립니다.
                    int personal = state.PersonalGoldOf(actor.id);
                    result.ConfiscatedGold = personal;
                    state.AddPersonalGold(actor.id, -personal);
                    result.Message += " " + L.F(
                        "log_commoner_raid_confiscated", personal);
                    if (personal < 50 &&
                        state.PrisonCityWithSpaceFor(
                            caravan.FactionId,
                            caravan.OriginCityId, actor.id) != null)
                    {
                        result.Imprisoned = true;
                        result.Captured = !own;
                        result.ArrestedOwn = own;
                        result.SentenceMonths = enemy ? 0 : 3;
                        state.ImprisonOfficer(actor.id,
                            caravan.FactionId, actorFactionId,
                            caravan.OriginCityId,
                            enemy ? -1 : state.TurnCount + 3);
                        if (actorFactionId ==
                                state.PlayerFactionId ||
                            caravan.FactionId ==
                                state.PlayerFactionId)
                            state.Alerts.Add(result.Message);
                    }
                    else if (personal < 50)
                    {
                        // 감옥 정원이 꽉 차 수감할 수 없으면
                        // 소지금 몰수만 하고 석방됩니다.
                        result.Message += " " + L.F(
                            "log_prison_full_released",
                            L.Name(actor));
                    }
                }
                // 병력이 모두 소진되고 체력이 떨어지면 포로 가능
                bool exhausted = result.PrivateAfter <=
                    Math.Max(10, result.PrivateBefore / 10);
                if (!commoner && exhausted &&
                    battle.AttackerHpRatio < 0.4f &&
                    rng.Next(100) < 65)
                {
                    if (own)
                    {
                        // 자국 호위에게 붙잡힘: 벌금·신뢰도 하락
                        result.ArrestedOwn = true;
                        state.AddPersonalGold(actor.id,
                            -Math.Min(200, state.PersonalGoldOf(actor.id)));
                        result.TrustDelta = -10;
                        state.AddTrust(actor.id, -10);
                        result.Message += " " +
                            L.Get("log_tax_raid_arrested");
                    }
                    else if (caravan.FactionId != "Neutral")
                    {
                        result.Captured = true;
                        result.Message += " " +
                            L.Get("log_tax_raid_captured");
                        state.CaptureOfficerForStakeDuel(actor.id,
                            actorFactionId, caravan.FactionId, rng);
                    }
                }
                if(street && !witnessed)result.Message=L.Name(actor)+" · 약탈 실패";
                if (penalize && !result.ArrestedOwn)
                {
                    // 실패하면 목격자가 남아 모두 죽이기 선택이어도
                    // 신뢰도가 떨어집니다.
                    result.TrustDelta = -5;
                    state.AddTrust(actor.id, -5);
                    if (own && origin != null)
                        origin.Morale = Math.Max(0, origin.Morale - 5);
                    if (peaceful &&
                        caravan.FactionId != "Neutral")
                        state.AddRelation(actorFactionId,
                            caravan.FactionId, -10);
                }
            }
            state.AddLog(result.Message);
            return result;
        }




        /// <summary>관청에서 가까울수록 순찰병이 많습니다.
        /// 관청 건물 앞이면 치안·중요도에 따라 최대 100명까지
        /// 몰려오고, 먼 민가 쪽은 한 자릿수~십수 명입니다.
        /// distance는 도시 시뮬레이션(1180x600) 단위 거리입니다.</summary>
        public static int PatrolTroopsAt(GameState state,
            string cityId, float distance, bool atOffice)
        {
            CityState cs = null;
            if (state != null && cityId != null)
                state.Cities.TryGetValue(cityId, out cs);
            int security = cs != null ? cs.Security : 50;
            int importance = cs != null && cs.Def != null
                ? cs.Def.importance : 3;
            if (atOffice || distance <= 140f)
                return Math.Max(60, Math.Min(100,
                    70 + security / 5 + importance * 3));
            float proximity = Math.Max(0f, Math.Min(1f,
                1f - distance / 680f));
            float scale = 0.55f + security / 200f +
                importance / 20f;
            return Math.Max(6, Math.Min(100, (int)Math.Round(
                8 + proximity * proximity * 92f * scale)));
        }

        /// <summary>순찰병을 이끄는 순찰 무장(가상 장수).
        /// 일기토 화면에서 유저 무장과 맞붙습니다.</summary>
        public static Officer PatrolOfficer(GameState state,
            CityCommoner commoner)
        {
            CityState cs = null;
            if (state != null && commoner != null)
                state.Cities.TryGetValue(commoner.CityId, out cs);
            int security = cs != null ? cs.Security : 50;
            int importance = cs != null && cs.Def != null
                ? cs.Def.importance : 3;
            int h = Hash(commoner != null ? commoner.Id : "patrol");
            string surname = SurnameKo[h % SurnameKo.Length];
            return new Officer
            {
                id = "patrol_officer_" + h,
                name_ko = "순찰대장 " + surname + "모",
                name_en = "Patrol Captain " +
                    SurnameEn[h % SurnameEn.Length],
                portrait_id = "male_" +
                    (h % 120 + 1).ToString("00"),
                stats = new OfficerStats
                {
                    leadership = Math.Min(85,
                        45 + security / 3 + importance * 2),
                    might = Math.Min(88,
                        50 + security / 4 + importance * 3),
                    intelligence = 45 + security / 5,
                    politics = 50,
                    charm = 45,
                },
            };
        }

        private static float CommonerOfficeDistance(int index, int h)
        {
            // 민가(402,-160) -> 상가(402,160) 경로 위 위상 위치
            float phase = (h % 100) / 100f;
            float cycle = phase % 2f;
            float u = cycle < 1f ? cycle : 2f - cycle;
            float x = 402f, y = -160f + u * 320f;
            float dx = x, dy = y - 160f;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>이번 달 도시 민간인 8명(상인 남녀 각
        /// 1명 + 시민 남자 3명·여자 3명, 결정적 생성). 이미
        /// 약탈한 민간인은 제외합니다.</summary>
        public static List<CityCommoner> CityCommoners(
            GameState state, string cityId,int count=8)
        {
            var list = new List<CityCommoner>();
            if (state == null || string.IsNullOrEmpty(cityId))
                return list;
            CityState cs;
            if (!state.Cities.TryGetValue(cityId, out cs) ||
                cs == null || cs.Def == null) return list;
            for (int i = 0; i < count; i++)
            {
                string id = "commoner|" + cityId + "|" +
                    state.TurnCount + "|" + i;
                if (state.RaidedTaxCaravans.Contains(id)) continue;
                int h = Hash(id);
                // 구성 고정: 0=상인 남, 1=상인 여, 2~4=시민 남,
                // 5~7=시민 여. 도시·턴 해시로 시작 위치만 돌려
                // 매번 같은 자리에 같은 역할이 서지 않게 합니다.
                int slot = (i + (Hash(cityId + "|" +
                    state.TurnCount) % 8)) % 8;
                bool merchant = slot < 2;
                bool female = slot == 1 || slot >= 5;
                int si = h % SurnameKo.Length;
                int gi = (h / 11) % WomanKo.Length;
                var profile = CommonWomanProfile.Roll(
                    new Random(h % 100000 + 1));
                list.Add(new CityCommoner
                {
                    Id = id,
                    CityId = cityId,
                    FactionId = cs.OwnerFactionId,
                    Female = female,
                    Role = merchant ? "merchant" : "citizen",
                    NameKo = SurnameKo[si] + (female
                        ? WomanKo[gi] : ManKo[(h / 11) % ManKo.Length]),
                    NameEn = (female ? WomanEn[gi]
                        : ManEn[(h / 11) % ManEn.Length]) +
                        " " + SurnameEn[si],
                    FamilyNameKo = SurnameKo[si] + "가",
                    FamilyNameEn = SurnameEn[si] + " family",
                    FaceSeed = h % 100000 + 1,
                    // 상인은 장사 밑천을 더 들고 다닙니다.
                    Gold = (merchant ? 45 + cs.Commerce / 2 : 10) +
                        h % 50 + cs.Commerce / 3 +
                        cs.Def.importance * 5,
                    // 관청(0,160)에서 가까울수록 순찰병이 많음.
                    // 이동 위상 기준 현재 위치로 근사하고, 클릭
                    // 시점에는 실제 토큰 위치로 다시 계산합니다.
                    OfficeDistance = CommonerOfficeDistance(i, h),
                    GuardTroops = PatrolTroopsAt(state, cityId,
                        CommonerOfficeDistance(i, h), false),
                    Charm = profile.Charm,
                    Intelligence = Math.Min(95,
                        profile.Intelligence + (merchant ? 12 : 0)),
                    Politics = Math.Min(95,
                        profile.Politics + (merchant ? 8 : 0)),
                    Housekeeping = profile.Housekeeping,
                    Phase = (h % 100) / 100f,
                    Speed = 0.025f + (h % 20) / 1000f,
                });
            }
            return list;
        }

        private static TaxCaravan CommonerCaravan(
            CityCommoner commoner)
        {
            return new TaxCaravan
            {
                Id = commoner.Id,
                OriginCityId = commoner.CityId,
                CapitalCityId = commoner.CityId,
                FactionId = commoner.FactionId,
                Gold = commoner.Gold,
                Rice = 0,
                EscortTroops = commoner.GuardTroops,
                MerchantNameKo = commoner.FamilyNameKo,
                MerchantNameEn = commoner.FamilyNameEn,
                // 여자 백성 본인이 처우 대상(성인 딸로 기록).
                FamilyKind = commoner.Female ? "daughter" : "",
                FamilyNameKo = commoner.NameKo,
                FamilyNameEn = commoner.NameEn,
                FaceSeed = commoner.FaceSeed,
                FamilyCharm = commoner.Charm,
                FamilyIntelligence = commoner.Intelligence,
                FamilyPolitics = commoner.Politics,
                FamilyHousekeeping = commoner.Housekeeping,
            };
        }

        /// <summary>일반 백성 약탈: 상인단 약탈과 같은 사병 전투·
        /// 신뢰도·민심·원한 규칙. 자국·평화·중립은 신뢰도 하락,
        /// 적국(전쟁 중)은 하락 없음. 여자면 승리 후 처우 선택.</summary>
        public static TaxRaidResult RaidCommoner(GameState state,
            CityCommoner commoner, Random rng)
        {
            if (state == null || commoner == null) return null;
            return RaidForActor(state, CommonerCaravan(commoner),
                RaidActor(state), state.PlayerFactionId, rng,
                false, true);
        }

        /// <summary>수동 일기토 결과로 도시 백성 약탈을 정산합니다.
        /// participatingPrivate는 일기토에 참여한 사병 1/100
        /// 규모이며 손실은 원래 사병 수로 환산됩니다.</summary>
        public static TaxRaidResult RaidCommonerManual(
            GameState state, CityCommoner commoner,
            int patrolTroops, BattleResult battle,
            int participatingPrivate, Random rng)
        {
            if (state == null || commoner == null) return null;

            commoner.GuardTroops = patrolTroops;
            return RaidForActor(state, CommonerCaravan(commoner),
                RaidActor(state), state.PlayerFactionId, rng,
                false, true, battle, participatingPrivate);
        }

        /// <summary>지정 장수의 백성 약탈을 관전한 일기토
        /// 결과로 정산합니다(도시 전경 약탈 말풍선 클릭).</summary>
        public static TaxRaidResult RaidCommonerManualForActor(
            GameState state, CityCommoner commoner, Officer actor,
            string actorFactionId, int patrolTroops,
            BattleResult battle, int participatingPrivate,
            Random rng)
        {
            if (state == null || commoner == null) return null;

            commoner.GuardTroops = patrolTroops;
            return RaidForActor(state, CommonerCaravan(commoner),
                actor, actorFactionId, rng, false, true, battle,
                participatingPrivate);
        }

        public static TaxRaidResult RaidCommonerForActor(
            GameState state, CityCommoner commoner, Officer actor,
            string actorFactionId, Random rng)
        {
            if (state == null || commoner == null) return null;
            return RaidForActor(state, CommonerCaravan(commoner),
                actor, actorFactionId, rng, false, true);
        }

        /// <summary>중립지역 탐색 중 만나는 상인단. 조세 행렬과
        /// 같은 운반량·호위·가족 동행(35%) 규칙을 씁니다.</summary>
        private static TaxCaravan NeutralMerchant(GameState state,
            CityState neutralCity, Officer actor)
        {
            string id = "neutral|" + neutralCity.Id + "|" +
                        actor.id + "|" + state.TurnCount;
            if (state.RaidedTaxCaravans.Contains(id)) return null;
            int h = Hash(id);
            int gold = Math.Max(20,
                neutralCity.Def.importance * 20 +
                neutralCity.Commerce / 2);
            int rice = Math.Max(100, neutralCity.Cultivation *
                neutralCity.Def.importance * 5);
            var caravan = new TaxCaravan
            {
                Id = id,
                OriginCityId = neutralCity.Id,
                CapitalCityId = neutralCity.Id,
                FactionId = "Neutral",
                Gold = gold,
                Rice = rice,
                EscortTroops = 200 + gold * 2 + rice / 8 +
                    neutralCity.Security * 2,
                MerchantNameKo = MerchantKo[h % MerchantKo.Length],
                MerchantNameEn = MerchantEn[h % MerchantEn.Length],
                FaceSeed = h % 100000 + 1,
            };
            FillFamily(caravan, h);
            return caravan;
        }

        /// <summary>약탈 대상 선정: 적국 행렬은 당연히 최우선,
        /// 다음은 중립지역 상인단(85%), 그다음 평화 타국 행렬.
        /// 자국 행렬은 다른 대상이 없을 때만 드물게 고릅니다.</summary>
        private static TaxCaravan FindRaidTarget(GameState state,
            Officer actor, string factionId, Random rng)
        {
            string cityId;
            CityState actorCity = null;
            if (state.OfficerCity.TryGetValue(actor.id, out cityId))
                state.Cities.TryGetValue(cityId, out actorCity);
            var neutralCities = new List<CityState>();
            var adjacentCityIds = new HashSet<string>();
            if (actorCity != null && actorCity.Def != null &&
                actorCity.Def.connections != null)
                foreach (CityConnection conn in
                         actorCity.Def.connections)
                {
                    adjacentCityIds.Add(conn.to);
                    CityState other;
                    if (state.Cities.TryGetValue(conn.to, out other) &&
                        other.OwnerFactionId == "Neutral")
                        neutralCities.Add(other);
                }
            // 적국 행렬은 당연히 약탈 대상입니다(신뢰도 하락
            // 없음). 인접 적국 행렬이 있으면 최우선으로 고릅니다.
            var enemies = new List<TaxCaravan>();
            var peacefuls = new List<TaxCaravan>();
            TaxCaravan own = null;
            foreach (TaxCaravan c in ActiveCaravans(state))
            {
                if (adjacentCityIds.Count > 0 &&
                    !adjacentCityIds.Contains(c.OriginCityId) &&
                    !adjacentCityIds.Contains(c.CapitalCityId))
                    continue;
                if (c.FactionId == factionId) own = own ?? c;
                else if (DiplomacyAdvisor.AtWar(state, factionId,
                             c.FactionId)) enemies.Add(c);
                else peacefuls.Add(c);
            }
            // 표적 선택도 필요를 따릅니다. 처 없는 장수는
            // 가족이 동행한 상단을 골라 노리고, 기혼자는
            // 금·쌀이 많은 행렬을 노립니다.
            bool needWife = MarriageSystem.SpousesOf(
                state, actor.id).Count == 0;
            Func<List<TaxCaravan>, TaxCaravan> pick = list =>
            {
                if (list.Count == 0) return null;
                if (needWife)
                {
                    var withFamily = list.FindAll(c =>
                        !string.IsNullOrEmpty(c.FamilyKind));
                    if (withFamily.Count > 0)
                        return withFamily[
                            rng.Next(withFamily.Count)];
                }
                list.Sort((a, b) => (b.Gold + b.Rice / 10)
                    .CompareTo(a.Gold + a.Rice / 10));
                return list[0];
            };
            TaxCaravan enemy = pick(enemies);
            if (enemy != null) return enemy;
            // 중립지역 탐색: 인접 중립 도시 상인단은 높은
            // 확률(85%)로 약탈 대상으로 고릅니다.
            if (neutralCities.Count > 0 && rng.Next(100) < 85)
            {
                // 처 없는 장수는 인접 중립 상단 중 가족이
                // 동행한 쪽을 골라 노립니다.
                TaxCaravan chosen = null;
                foreach (CityState nc in neutralCities)
                {
                    TaxCaravan m = NeutralMerchant(state, nc, actor);
                    if (m == null) continue;
                    if (chosen == null) chosen = m;
                    if (needWife &&
                        !string.IsNullOrEmpty(m.FamilyKind))
                    { chosen = m; break; }
                    if (!needWife &&
                        m.Gold + m.Rice / 10 >
                        chosen.Gold + chosen.Rice / 10)
                        chosen = m;
                }
                if (chosen != null) return chosen;
            }
            TaxCaravan peaceful = pick(peacefuls);
            if (peaceful != null) return peaceful;
            if (neutralCities.Count > 0)
                return NeutralMerchant(state,
                    neutralCities[rng.Next(neutralCities.Count)],
                    actor);
            // 자국 행렬은 장수 부족 압박이 클 때만 드물게.
            if (own != null &&
                state.OfficerScarcityPressure(factionId) >= 18 &&
                rng.Next(100) < 15)
                return own;
            return null;
        }

        /// <summary>
        /// AI 장수의 월간 약탈 행위. 확률 보너스로 배우자를
        /// 주는 게 아니라, 장수가 부족한 소국 장수가 신뢰도
        /// 하락을 감수하고 약탈을 자주 선택하며 그 보상(금·쌀·
        /// 사병 흡수, 정해진 35% 가족 동행 시 처우)으로
        /// 배우자까지 얻는 구조입니다. 큰 세력 장수는 드물게만
        /// 선택합니다. 플레이어 세력은 직접 고르므로 제외합니다.
        /// </summary>
        /// <summary>AI 백성 약탈 도시 선호도: 적국 3, 중립 2,
        /// 평화 타국 1, 자국 0.</summary>
        private static int CommonerCityRank(GameState state,
            string factionId, string cityId)
        {
            CityState cs;
            if (cityId == null ||
                !state.Cities.TryGetValue(cityId, out cs)) return -1;
            if (cs.OwnerFactionId == factionId) return 0;
            if (cs.OwnerFactionId == "Neutral") return 2;
            return DiplomacyAdvisor.AtWar(state, factionId,
                cs.OwnerFactionId) ? 3 : 1;
        }

        public static void ProcessMonthlyRaids(GameState state,
            Random rng)
        {
            if (state == null || rng == null) return;
            foreach (FactionState faction in
                     new List<FactionState>(state.Factions.Values))
            {
                if (faction == null || !faction.Alive ||
                    faction.IsPlayer || faction.Id == "Neutral")
                    continue;
                int officers = state.OfficerCountOf(faction.Id);
                // 세력당 월 약탈 행위 상한: 소국 1회, 대국 최대 4회.
                // 빈도 차이는 장수당 선택 확률에서 나옵니다.
                int cap = Math.Min(4, 1 + officers / 25);
                int done = 0;
                var candidates = state.OfficersOf(faction.Id);
                // 순서를 섞어 특정 장수만 계속 약탈하지 않게 합니다.
                for (int i = candidates.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    Officer tmp = candidates[i];
                    candidates[i] = candidates[j];
                    candidates[j] = tmp;
                }
                // 미혼자를 정렬로 앞세우지 않습니다. 처 없는
                // 장수는 필요 동기(RaidActionChance)가 높아
                // 스스로 더 자주 자원하고, 기혼자는 돈·사병
                // 목표가 있을 때만 움직입니다. 상한 슬롯은
                // 먼저 자원한 장수가 씁니다.
                foreach (Officer actor in candidates)
                {
                    if (done >= cap) break;
                    if (actor == null ||
                        state.DeadOfficers.Contains(actor.id) ||
                        state.PrisonerOf.ContainsKey(actor.id) ||
                        MarriageSystem.IsFemaleOfficer(actor.id))
                        continue;
                    int age = state.AgeOf(actor);
                    if (age >= 0 && (age < 18 || age > 60)) continue;
                    // 사병이 어느 정도 있어야 약탈을 감행합니다.
                    if (OfficerLife.PrivateTroopsOf(state, actor.id) <
                        250) continue;
                    bool unmarried = MarriageSystem.SpousesOf(
                        state, actor.id).Count == 0;
                    if (rng.Next(100) >= state.RaidActionChance(
                            actor, faction.Id))
                        continue;
                    // 도시 일반 백성 약탈도 같은 행위 빈도로
                    // 선택합니다(매력·신뢰도 낮을수록 자주).
                    // 자기 도시 백성이 대부분이라 신뢰도·민심
                    // 하락을 감수하는 악행입니다.
                    TaxRaidResult result = null;
                    TaxCaravan target = null;
                    // AI 대상 조정: 신뢰도 낮을수록 자주 하지만
                    // 자국·관청 근처는 잘 안 합니다. 백성 약탈은
                    // 인접 적국/중립 도시를 우선하고, 자국 백성은
                    // 신뢰도 40 미만일 때만 드물게(8%), 관청에서
                    // 먼 백성(순찰 적음)만 고릅니다. 소국 장수가
                    // 다 감옥 가지 않도록 수감자가 있으면 그 달
                    // 약탈을 쉬고, 소지금이 벌금보다 적으면 자국
                    // 백성 약탈은 하지 않습니다(구속 위험 회피).
                    int imprisoned = 0;
                    foreach (var kv in state.PrisonerOrigin)
                        if (kv.Value == faction.Id) imprisoned++;
                    bool prisonRisk = imprisoned >=
                        Math.Max(1, officers / 8);
                    // 민간인 선호도: 직급 낮고 돈 적은 무장은
                    // 상인단보다 가까운 민간인을 먼저 노립니다.
                    if (!prisonRisk && rng.Next(100) <
                        state.CommonerRaidPreference(actor))
                    {
                        string actorCityId;
                        state.OfficerCity.TryGetValue(actor.id,
                            out actorCityId);
                        var cityPool = new List<string>();
                        CityState actorCity;
                        if (actorCityId != null && state.Cities
                                .TryGetValue(actorCityId,
                                    out actorCity) &&
                            actorCity.Def != null &&
                            actorCity.Def.connections != null)
                            foreach (CityConnection conn in
                                     actorCity.Def.connections)
                                cityPool.Add(conn.to);
                        // 적국 > 중립 > 평화 > 자국(신뢰도 낮을 때만)
                        cityPool.Sort((a, b) =>
                            CommonerCityRank(state, faction.Id, b)
                            .CompareTo(CommonerCityRank(state,
                                faction.Id, a)));
                        string chosenCity = null;
                        foreach (string cid in cityPool)
                        {
                            CityState cst;
                            if (!state.Cities.TryGetValue(cid,
                                    out cst)) continue;
                            int rank = CommonerCityRank(state,
                                faction.Id, cid);
                            if (rank >= 2) { chosenCity = cid; break; }
                            if (rank == 1 && rng.Next(100) < 30)
                            { chosenCity = cid; break; }
                        }
                        if (chosenCity == null &&
                            state.TrustOf(actor.id) < 40 &&
                            state.PersonalGoldOf(actor.id) >= 50 &&
                            rng.Next(100) < 8)
                            chosenCity = actorCityId;
                        var commoners = chosenCity != null
                            ? CityCommoners(state, chosenCity)
                            : new List<CityCommoner>();
                        // 관청 근처(순찰 많음)는 피합니다.
                        commoners = commoners.FindAll(c =>
                            c.GuardTroops <= 45 ||
                            (state.TrustOf(actor.id) < 25 &&
                             actor.stats != null &&
                             actor.stats.might >= 85));
                        if (commoners.Count > 0)
                        {
                            var pool = commoners;
                            if (unmarried && rng.Next(100) < 85)
                            {
                                var women = commoners.FindAll(
                                    c => c.Female);
                                if (women.Count > 0) pool = women;
                            }
                            else if (!unmarried &&
                                     rng.Next(100) < 80)
                            {
                                // 기혼 장수는 처보다 소지금을
                                // 노려 남자 백성을 주로 고릅니다.
                                var men = commoners.FindAll(
                                    c => !c.Female);
                                if (men.Count > 0) pool = men;
                            }
                            // 순찰 적은 쪽 가중 선택
                            pool.Sort((a, b) =>
                                a.GuardTroops.CompareTo(
                                    b.GuardTroops));
                            CityCommoner victim = pool[
                                rng.Next(Math.Max(1,
                                    pool.Count / 2))];
                            result = RaidCommonerForActor(state,
                                victim, actor, faction.Id, rng);
                            if (result != null)
                                target = result.Caravan;
                        }
                    }
                    if (result == null)
                    {
                        target = FindRaidTarget(state, actor,
                            faction.Id, rng);
                        if (target == null) continue;
                        result = RaidForActor(state, target,
                            actor, faction.Id, rng, false);
                    }
                    if (result == null) continue;
                    done++;
                    if (target.FactionId == state.PlayerFactionId)
                        state.Alerts.Add(result.Message);
                    // 가족 처우: 정해진 신뢰도 기반 확률로 빼앗고,
                    // 아니면 놓아줍니다. 세력 크기 보너스는 없습니다.
                    ResolveFamilyAuto(state, result, rng);
                }
            }
        }

        /// <summary>AI 가족 처우 자동 선택: 신뢰도 기반 확률로
        /// 빼앗고 아니면 놓아줍니다. 처 없는 장수는 정실로,
        /// 정실이 있어도 측실로 들이는 경우가 많습니다.</summary>
        public static string ResolveFamilyAuto(GameState state,
            TaxRaidResult result, Random rng)
        {
            if (state == null || result == null || !result.Won ||
                result.Caravan == null ||
                string.IsNullOrEmpty(result.Caravan.FamilyKind) ||
                result.Actor == null) return null;
            if (rng == null) rng = new Random();
            Officer actor = result.Actor;
            int seize = state.FamilySeizeChance(actor.id,
                result.Caravan.FamilyKind);
            string choice = "release";
            if (rng.Next(100) < seize)
            {
                int sub = rng.Next(100);
                choice = MarriageSystem.HasPrimary(state, actor.id)
                    ? (sub < 75 ? "secondary" : "servant")
                    : (sub < 70 ? "primary"
                        : sub < 95 ? "secondary" : "servant");
            }
            return ResolveFamily(state, result, choice);
        }

        /// <summary>
        /// 동행 가족 처우: release / primary / secondary / servant.
        /// 비노출 가문 관계 기록으로만 남고, 빼앗으면 원한·관계가
        /// 반영됩니다. 가족을 빼앗는 것 자체는 신뢰도와 무관합니다.
        /// </summary>
        public static string ResolveFamily(GameState state,
            TaxRaidResult result, string choice)
        {
            if (state == null || result == null || !result.Won ||
                result.Caravan == null ||
                string.IsNullOrEmpty(result.Caravan.FamilyKind))
                return null;
            TaxCaravan caravan = result.Caravan;
            Officer actor = result.Actor;
            if (choice == "servant" && !OfficerLife.HasRoom(state,actor.id)) choice = "release";
            var profile = new CommonWomanProfile
            {
                FaceSeed = caravan.FaceSeed,
                Charm = caravan.FamilyCharm,
                Intelligence = caravan.FamilyIntelligence,
                Politics = caravan.FamilyPolitics,
                Housekeeping = caravan.FamilyHousekeeping,
            };
            string msg;
            if (choice == "release" || string.IsNullOrEmpty(choice))
            {
                msg = L.F("log_tax_family_release",
                    L.IsEnglish ? caravan.FamilyNameEn
                                : caravan.FamilyNameKo);
                state.AddLog(msg);
                return msg;
            }
            if (choice == "servant")
            {
                state.OfficerServants.Add(new HouseholdServantRecord
                {
                    HolderOfficerId = actor.id,
                    NameKo = caravan.FamilyNameKo,
                    NameEn = caravan.FamilyNameEn,
                    OriginNameKo = caravan.MerchantNameKo,
                    OriginNameEn = caravan.MerchantNameEn,
                    Kind = caravan.FamilyKind,
                    Duty = "yard",
                    SinceTurn = state.TurnCount,
                    FaceSeed = caravan.FaceSeed,
                    Charm = profile.Charm,
                    Intelligence = profile.Intelligence,
                    Politics = profile.Politics,
                    Housekeeping = profile.Housekeeping,
                });
            }
            else
            {
                string rank = choice == "primary"
                    ? "primary" : "secondary";
                // 정실은 한 명만: 이미 있으면 측실로
                if (rank == "primary")
                    foreach (SpouseRecord s in state.OfficerSpouses)
                        if (s.HolderOfficerId == actor.id &&
                            s.Rank == "primary") rank = "secondary";
                state.OfficerSpouses.Add(new SpouseRecord
                {
                    HolderOfficerId = actor.id,
                    SpouseNameKo = caravan.FamilyNameKo,
                    SpouseNameEn = caravan.FamilyNameEn,
                    OriginNameKo = caravan.MerchantNameKo,
                    OriginNameEn = caravan.MerchantNameEn,
                    OriginFactionId = caravan.FactionId,
                    Kind = caravan.FamilyKind,
                    Rank = rank,
                    SinceTurn = state.TurnCount,
                    FaceSeed = caravan.FaceSeed,
                    Charm = profile.Charm,
                    Intelligence = profile.Intelligence,
                    Politics = profile.Politics,
                    Housekeeping = profile.Housekeeping,
                });
            }
            // 원한: 상인 호의 하락으로 기록. 아내/첩/딸을
            // 빼앗는 것 자체는 신뢰도와 상관없습니다(추가 하락 없음).
            int goodwill;
            state.MerchantGoodwill.TryGetValue(caravan.FactionId,
                out goodwill);
            state.MerchantGoodwill[caravan.FactionId] =
                Math.Max(0, goodwill - 20);
            if (caravan.FactionId != "Neutral" &&
                caravan.FactionId != result.ActorFactionId)
                state.AddRelation(result.ActorFactionId,
                    caravan.FactionId, -5);
            msg = L.F("log_tax_family_take",
                L.Name(actor),
                L.IsEnglish ? caravan.FamilyNameEn
                            : caravan.FamilyNameKo,
                L.Get(choice == "servant" ? "family_servant"
                    : choice == "primary" ? "family_primary"
                    : "family_secondary"));
            state.AddLog(msg);
            return msg;
        }
    }
}
