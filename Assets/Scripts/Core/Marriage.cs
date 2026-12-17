using System;
using System.Collections.Generic;
using ThreeDragons.Data;

namespace ThreeDragons.Core
{
    /// <summary>
    /// 혼인관계 기록. 가족 담보 이행 후 부인/성인 딸을 혼인관계로
    /// 맞이한 경우에만 생깁니다. 정실(primary)은 장수당 한 명,
    /// 측실(secondary)은 여럿 가능합니다. 성적 묘사나 미니게임 없이
    /// 가문 관계·세력 관계·충성/원한·자식(후계 후보) 수치로만
    /// 표현합니다. 자식은 화면 밖 이벤트로만 태어납니다.
    /// </summary>
    public class SpouseRecord
    {
        public string HolderOfficerId = "";   // 맞이한 장수
        public string OriginOfficerId = "";   // 원래 가문의 장수
        // 배우자 본인이 여성 장수 데이터에 있으면 그 장수 id
        // (예: 손책의 부인=대교). 없으면 빈 문자열.
        public string SpouseOfficerId = "";
        // 여성 장수가 아닌 일반 여성(주점 도박 일반 손님의 아내/성인 딸)
        // 이름과 원래 집안(일반 손님) 이름. 장수 기록이면 빈 값.
        public string SpouseNameKo = "";
        public string SpouseNameEn = "";
        public string OriginNameKo = "";
        public string OriginNameEn = "";
        public string OriginFactionId = "";
        public string Kind = "";              // wife / daughter
        public string Rank = "secondary";     // primary(정실) / secondary(측실)
        public int SinceTurn;
        public int Children;                  // 화면 밖 자식 이벤트 수
        // 일반 여성 랜덤 얼굴/능력치(0이면 구버전/유명 여성이라 미정)
        public int FaceSeed;
        public int Charm;
        public int Intelligence;
        public int Politics;
        public int Housekeeping;
        // 가문 자손 잇기 선택 상태. 자식은 자연발생하지 않고
        // 플레이어/AI가 선택해 시작한 뒤에만 확률 판정됩니다.
        public int LastHeirAttemptTurn = -999;
        public int HeirDueTurn = -1;
        public bool HeirWillSucceed;
        // 자식 성별은 임신(자손 잇기 시작) 시점에 정해집니다.
        public string HeirGender = "";
        // 하녀 혼인 제안으로 맺어진 경우 제안한 장수 id(인척 관계 근거)
        public string ArrangedByOfficerId = "";
    }

    /// <summary>
    /// 인척 관계 기록. 내 하녀를 같은 세력 장수에게 혼인 제안해
    /// 성립하면 제안한 장수와 상대 장수 사이에 혈연/인척 관계가
    /// 생깁니다. 친밀도·충성도·이반 확률 수치로만 반영합니다.
    /// </summary>
    public class InLawRelationRecord
    {
        public string OfficerAId = "";  // 제안한 장수
        public string OfficerBId = "";  // 하녀를 맞이한 장수
        public string WomanNameKo = "";
        public string WomanNameEn = "";
        public string Rank = "secondary";
        public int SinceTurn;
    }

    /// <summary>
    /// 일반 여성(주점 도박 일반 손님의 아내/성인 딸)의 랜덤 얼굴과
    /// 능력치. 얼굴은 FaceSeed로 절차적 초상화 조합(얼굴형/머리/
    /// 장식 등)을 재현하고, 능력치는 처우 선택 화면에서 보고
    /// 정실/측실/하녀/놓아주기를 판단하는 재료입니다.
    /// </summary>
    public class CommonWomanProfile
    {
        public int FaceSeed;
        public int Charm;        // 매력(용모 인상 포함)
        public int Intelligence; // 지력
        public int Politics;     // 정치(살림 규모 관리)
        public int Housekeeping; // 가사(마당·부엌 일 솜씨)

        public static CommonWomanProfile Roll(Random rng)
        {
            if (rng == null) rng = new Random();
            return new CommonWomanProfile
            {
                FaceSeed = rng.Next(1, int.MaxValue),
                // 두 주사위 평균으로 극단값을 줄인 분포. 일반 여성은
                // 장수인 여성 무장보다 하한·상한이 모두 낮습니다
                // (매력 상한 85, 지력·정치 상한 80, 가사 상한 90).
                Charm = RollStat(rng, 15, 55, CommonCharmCap),
                Intelligence = RollStat(rng, 20, 50,
                    CommonIntelligenceCap),
                Politics = RollStat(rng, 20, 50, CommonPoliticsCap),
                Housekeeping = RollStat(rng, 25, 50,
                    CommonHousekeepingCap),
            };
        }

        public const int CommonCharmCap = 85;
        public const int CommonIntelligenceCap = 80;
        public const int CommonPoliticsCap = 80;
        public const int CommonHousekeepingCap = 90;

        private static int RollStat(Random rng, int baseValue,
            int span, int cap)
        {
            int v = baseValue + (rng.Next(span) + rng.Next(span)) / 2
                + rng.Next(16);
            return Math.Max(5, Math.Min(cap, v));
        }
    }

    /// <summary>
    /// 하녀 처우 기록. 자택 마당을 쓸거나 부엌에서 일하는 가사
    /// 담당 상태로만 기록하며 성적 묘사는 없습니다. 가사 능력치가
    /// 높으면 가문 수치에 소폭 반영됩니다.
    /// </summary>
    public class HouseholdServantRecord
    {
        public string OfficerId, OriginId, OriginFaction, Arranged;
        public int Children;
        public string HolderOfficerId = "";
        public string NameKo = "";
        public string NameEn = "";
        public string OriginNameKo = "";
        public string OriginNameEn = "";
        public string Kind = "";   // wife / daughter
        public string Duty = "yard"; // yard(마당) / kitchen(부엌)
        public int SinceTurn;
        public int FaceSeed;
        public int Charm;
        public int Intelligence;
        public int Politics;
        public int Housekeeping;
        // 가문 자손 잇기 선택 상태(배우자와 같은 규칙)
        public int LastHeirAttemptTurn = -999;
        public int HeirDueTurn = -1;
        public bool HeirWillSucceed;
        public string HeirGender = "";
    }

    /// <summary>
    /// 화면 밖 가문 이벤트로 태어난 자식 기록. 능력치는 출산 시점에
    /// 항목별로 부모 중 한 명을 따라가는 유전으로 확정되는 성인
    /// 예상 능력치이며, 드물게 한 항목이 부모 둘보다 나은 재능이
    /// 발생합니다(하녀 자식도 같은 기회). 성장하면 후계 후보로
    /// 실제 장수 능력치에 반영할 수 있도록 OfficerStats로 변환할
    /// 수 있습니다. 성적 묘사는 없습니다.
    /// </summary>
    public class ChildRecord
    {
        public string FatherOfficerId = "";
        public string MotherOfficerId = ""; // 여성 장수면 그 id
        public string MotherNameKo = "";
        public string MotherNameEn = "";
        public string MotherRank = "secondary"; // primary/secondary/servant
        public int BirthTurn;
        public int BirthYear;
        public int Leadership;
        public int Might;
        public int Intelligence;
        public int Politics;
        public int Charm;
        public int Potential;      // 다섯 능력 평균
        public string TalentStat = ""; // 부모 둘보다 나은 항목 키(없으면 빈 값)
        public bool Matured;       // 16세 성장 완료 여부
        // 역사적 자식이 아니면 적당한 기본 이름이 정해지고,
        // 유저 세력 자식은 출산 이벤트에서 이름을 바꿀 수 있습니다.
        public string NameKo = "";
        public string NameEn = "";
        public string DefaultNameKo = "";
        public string DefaultNameEn = "";
        public bool IsHistorical;  // 역사적 자식이면 이름 고정
        public string HistoricalChildOfficerId = "";
        // 신무장이 될 때 남성/여성 둘 다 가능합니다.
        public string Gender = "male"; // male / female
        public string OfficerId = "";  // 성장 후 신무장 id
        // 장성 시 배정된 가상 초상화 id(male_01 등, 역사적 자식은 빈 값)
        public string PortraitId = "";
        public bool NamingPending; // 유저 이름 입력 대기
    }

    /// <summary>
    /// 역사적 자식 정의(아버지+어머니 -> 자식 장수). 역사적
    /// 자식은 어머니가 해당 남편과 같은 세력에서 혼인관계일
    /// 때만 태어나고, 아니면 그 역사적 자식은 태어나지 않습니다
    /// (일반 자식으로 대체되어 기본 이름이 제안됩니다).
    /// </summary>
    public class HistoricalChildDef
    {
        public string FatherOfficerId;
        public string MotherOfficerId;
        public string ChildOfficerId;
    }

    /// <summary>
    /// 적장 포로/세력 멸망 시 그 가문의 부인/성인 딸을 혼인관계로
    /// 맞이할지 정하는 선택 대기 이벤트. 유부녀인 경우 원래 남편/
    /// 가문의 원한이 크게 남습니다. 성적 묘사 없이 가문 관계·
    /// 세력 관계·충성/원한 수치로만 처리합니다.
    /// </summary>
    public class PendingCaptureMarriage
    {
        public string CaptorFactionId = "";
        public string HolderOfficerId = "";   // 맞이할 장수(잡은 세력 군주)
        public string OriginOfficerId = "";   // 원래 가문의 장수(남편/아버지)
        public string OriginFactionId = "";
        public string Kind = "";              // wife / daughter
        public string Source = "";            // prisoner / faction_fall
        public int Turn;
    }

    /// <summary>
    /// 배우자가 있는 장수가 전쟁/병/자연사 등 특정 사유로 사망해
    /// 그 부인이 과부가 됐을 때, 같은 세력 군주가 측실(또는 기존
    /// 규칙 안에서 정실)로 들일지 정하는 선택 대기 이벤트.
    /// 가문으로 돌려보내기/의탁 유지/같은 세력 다른 장수에게
    /// 혼인 제안도 대안입니다(같은 세력이므로 석방은 없습니다). 성적 묘사
    /// 없이 가문 관계·평판(장수 충성도) 수치로만 처리합니다.
    /// </summary>
    public class PendingWidowMarriage
    {
        public string FactionId = "";         // 남편이 속했던 세력
        public string HolderOfficerId = "";   // 맞이할 장수(군주)
        public string DeadOfficerId = "";     // 사망한 남편
        // 과부 본인이 여성 장수 데이터에 있으면 그 장수 id.
        // 일반 여성이면 이름과 랜덤 얼굴/능력치를 함께 보관합니다.
        public string SpouseOfficerId = "";
        public string SpouseNameKo = "";
        public string SpouseNameEn = "";
        // 기존 배우자 기록에서 온 경우 그 기록의 종류/등급
        // (wife/daughter, primary/secondary). 기록이 없으면 빈 값.
        public string RecordKind = "";
        public string PreviousRank = "";
        public string Cause = "";  // war / illness / natural
        public int Turn;
        public int FaceSeed;
        public int Charm;
        public int Intelligence;
        public int Politics;
        public int Housekeeping;
    }

    /// <summary>
    /// 유명 여성(대교·소교·초선·두씨·변씨 등)이 판돈 담보 몰수나
    /// 포로/멸망 등으로 혼인관계가 될 때 한 번만 뜨는 특별 연출
    /// 대기 항목. 초상화 눈물 오버레이와 대사로만 표현합니다.
    /// </summary>
    public class PendingMarriageScene
    {
        public string SpouseOfficerId = ""; // 여성 장수 id(없으면 빈 값)
        public string SpouseNameKey = "";   // 장수 데이터에 없는 이름 키
        public string LineKey = "";         // 대사 로컬라이제이션 키
        public string HolderOfficerId = "";
        public string OriginOfficerId = "";
        public string Kind = "";            // wife / daughter
        public string Rank = "secondary";
        public int Turn;
        // 한 번만 발생 판정 키(여성 장수 id 또는 이름 키)
        public string SceneKey
        {
            get
            {
                return !string.IsNullOrEmpty(SpouseOfficerId)
                    ? SpouseOfficerId : SpouseNameKey;
            }
        }
    }

    /// <summary>
    /// 원래 가문 장수+종류(wife/daughter)를 실제 여성 인물로 잇는
    /// 정의. 여성 장수 데이터에 있으면 SpouseOfficerId로 초상화를
    /// 재사용하고, 두씨·추씨처럼 데이터에 없으면 이름 키만으로
    /// 절차적 초상화를 씁니다. 새 유명 여성은 이 표에 행을 추가하면
    /// 연출이 자동 확장됩니다.
    /// </summary>
    public class FamousSpouseDef
    {
        public string OriginOfficerId;
        public string Kind;
        public string SpouseOfficerId;
        public string SpouseNameKey;
        public string LineKey;
    }

    public static class MarriageSystem
    {
        public const int AffinityMarriageThreshold = 100;
        public const int MarriageProposalCooldownMonths = 6;
        public const int HeirStaminaCost = 2;
        // 출산은 매달 시도하는 것으로 봅니다. 대신 월간 임신
        // 확률을 낮게 잡고(정실 1.2%·측실 0.9%·하녀 0.7%,
        // 보너스 포함 최대 2.0%, 장수당 월 최대 2명 판정),
        // 배우자당 2명·장수당 총 3명 상한으로 자식이 너무
        // 많아 역사가 달라지는 것을 막습니다. 시뮬레이션에서
        // 이보다 높이면 30년 뒤 장수풀이 두 배 가까이 됩니다.
        public const int HeirCooldownMonths = 1;
        // 월간 임신 확률(‰)
        public const int MonthlyConceptionPrimary = 12;
        public const int MonthlyConceptionSecondary = 9;
        public const int MonthlyConceptionServant = 7;
        public const int HeirDueMonths = 9;
        public const int MaxChildrenPerSpouse = 2;
        public const int MaxChildrenPerOfficer = 3;
        // 여성 가임 기간은 40세까지로 봅니다. 41세부터는
        // 임신 판정을 하지 않습니다.
        public const int FemaleFertilityMaxAge = 40;
        // 쌍둥이 확률(‰): 실제 출산 쌍둥이 비율 약 1~2%를
        // 반영해 1.5%로 둡니다. 쌍둥이면 자녀 상한(배우자당
        // 2명·장수당 3명)을 한 명 초과할 수 있습니다.
        public const int TwinChancePermille = 15;

        // 여성 장수 id 목록. 본인이 포로/담보 대상이 되어 혼인관계가
        // 되는 경우에도 연출이 뜨도록 일반화합니다.
        private static readonly HashSet<string> FemaleOfficerIds =
            new HashSet<string>
            {
                "da_qiao", "xiao_qiao", "diao_chan", "zhen_ji",
                "cai_yan", "zhu_rong", "bian_furen", "wang_yi",
                "xin_xianying", "zhang_chunhua", "ma_yunlu",
                "sun_luban", "wang_yuanji", "yang_huiyu", "cao_jie",
                "empress_zhang_2", "jia_nanfeng", "lady_sun",
                "deng_mengnu", "lady_sun_6", "lady_he_2",
                "queen_himiko",
            };

        public static bool IsFemaleOfficer(string officerId)
        {
            return !string.IsNullOrEmpty(officerId) &&
                FemaleOfficerIds.Contains(officerId);
        }

        /// <summary>여성 신무장을 여성 장수 목록에 등록합니다.</summary>
        public static void RegisterFemaleOfficer(string officerId)
        {
            if (!string.IsNullOrEmpty(officerId))
                FemaleOfficerIds.Add(officerId);
        }

        // 여성 무장 배우자의 능력치 하한. 장수 데이터 능력치를 쓰되
        // 랜덤 일반 여성 하녀보다 하한이 높게 보장됩니다
        // (일반 여성: 매력 상한 85·지력/정치 상한 80, 하한은 5~25).
        public const int OfficerSpouseCharmFloor = 70;
        public const int OfficerSpouseIntelligenceFloor = 65;
        public const int OfficerSpousePoliticsFloor = 65;
        public const int OfficerSpouseHousekeepingFloor = 60;

        public static bool IsOfficerSpouse(SpouseRecord spouse)
        {
            return spouse != null &&
                IsFemaleOfficer(spouse.SpouseOfficerId);
        }

        private static Officer SpouseOfficer(GameState state,
            SpouseRecord spouse)
        {
            Officer o;
            if (state != null && state.Data != null &&
                spouse != null &&
                !string.IsNullOrEmpty(spouse.SpouseOfficerId) &&
                state.Data.OfficerById.TryGetValue(
                    spouse.SpouseOfficerId, out o))
                return o;
            return null;
        }

        /// <summary>배우자 유효 매력(여성 무장은 하한 70 보장).</summary>
        public static int EffectiveSpouseCharm(GameState state,
            SpouseRecord spouse)
        {
            if (spouse == null) return 50;
            if (IsOfficerSpouse(spouse))
            {
                Officer o = SpouseOfficer(state, spouse);
                int v = Math.Max(spouse.Charm,
                    o != null && o.stats != null ? o.stats.charm : 0);
                return Math.Max(OfficerSpouseCharmFloor, v);
            }
            if (spouse.Charm > 0)
                return Math.Min(CommonWomanProfile.CommonCharmCap,
                    spouse.Charm);
            return 50;
        }

        public static int EffectiveSpouseIntelligence(
            GameState state, SpouseRecord spouse)
        {
            if (spouse == null) return 50;
            if (IsOfficerSpouse(spouse))
            {
                Officer o = SpouseOfficer(state, spouse);
                int v = Math.Max(spouse.Intelligence,
                    o != null && o.stats != null
                        ? o.stats.intelligence : 0);
                return Math.Max(OfficerSpouseIntelligenceFloor, v);
            }
            if (spouse.Intelligence > 0)
                return Math.Min(
                    CommonWomanProfile.CommonIntelligenceCap,
                    spouse.Intelligence);
            return 50;
        }

        public static int EffectiveSpousePolitics(GameState state,
            SpouseRecord spouse)
        {
            if (spouse == null) return 50;
            if (IsOfficerSpouse(spouse))
            {
                Officer o = SpouseOfficer(state, spouse);
                int v = Math.Max(spouse.Politics,
                    o != null && o.stats != null
                        ? o.stats.politics : 0);
                return Math.Max(OfficerSpousePoliticsFloor, v);
            }
            if (spouse.Politics > 0)
                return Math.Min(
                    CommonWomanProfile.CommonPoliticsCap,
                    spouse.Politics);
            return 50;
        }

        public static int EffectiveSpouseHousekeeping(
            GameState state, SpouseRecord spouse)
        {
            if (spouse == null) return 50;
            if (IsOfficerSpouse(spouse))
                return Math.Max(OfficerSpouseHousekeepingFloor,
                    Math.Max(spouse.Housekeeping,
                        EffectiveSpousePolitics(state, spouse) - 5));
            if (spouse.Housekeeping > 0)
                return Math.Min(
                    CommonWomanProfile.CommonHousekeepingCap,
                    spouse.Housekeeping);
            if (spouse.Politics > 0)
                return Math.Min(
                    CommonWomanProfile.CommonPoliticsCap,
                    spouse.Politics);
            return 50;
        }

        /// <summary>
        /// 배우자 종합 능력 점수. 여성 무장은 하한 보장으로
        /// 랜덤 하녀보다 평균·최저가 모두 높습니다.
        /// </summary>
        public static int SpouseAbilityScore(GameState state,
            SpouseRecord spouse)
        {
            return EffectiveSpouseCharm(state, spouse) +
                EffectiveSpouseIntelligence(state, spouse) +
                EffectiveSpousePolitics(state, spouse) +
                EffectiveSpouseHousekeeping(state, spouse);
        }

        /// <summary>
        /// 자식 잠재력(후계 후보 자질) 점수. 양친 능력 평균에
        /// 여성 무장 배우자 보너스를 더해, 랜덤 하녀보다 유리합니다.
        /// </summary>
        public static int ChildPotential(GameState state,
            SpouseRecord spouse)
        {
            if (spouse == null) return 50;
            int mother = SpouseAbilityScore(state, spouse) / 4;
            Officer holder = null;
            if (state != null && state.Data != null)
                state.Data.OfficerById.TryGetValue(
                    spouse.HolderOfficerId ?? "", out holder);
            int father = holder != null && holder.stats != null
                ? (holder.stats.leadership + holder.stats.might +
                   holder.stats.intelligence +
                   holder.stats.politics + holder.stats.charm) / 5
                : 50;
            int potential = (mother + father) / 2;
            if (IsOfficerSpouse(spouse)) potential += 8;
            return Math.Max(20, Math.Min(99, potential));
        }

        public static int ChildPotential(GameState state,
            HouseholdServantRecord servant)
        {
            if (servant == null) return 50;
            int mother = (Math.Min(
                    CommonWomanProfile.CommonCharmCap,
                    servant.Charm) +
                Math.Min(CommonWomanProfile.CommonIntelligenceCap,
                    servant.Intelligence) +
                Math.Min(CommonWomanProfile.CommonPoliticsCap,
                    servant.Politics) +
                Math.Min(CommonWomanProfile.CommonHousekeepingCap,
                    servant.Housekeeping)) / 4;
            Officer holder = null;
            if (state != null && state.Data != null)
                state.Data.OfficerById.TryGetValue(
                    servant.HolderOfficerId ?? "", out holder);
            int father = holder != null && holder.stats != null
                ? (holder.stats.leadership + holder.stats.might +
                   holder.stats.intelligence +
                   holder.stats.politics + holder.stats.charm) / 5
                : 50;
            return Math.Max(20, Math.Min(99, (mother + father) / 2));
        }

        // 자식 능력치 유전: 항목마다 부모 중 한 명을 따라가고
        // 소폭 변동이 붙습니다. 드물게 한 항목은 부모 둘보다
        // 나은 재능이 발생합니다. 하녀 자식도 같은 확률입니다.
        public const int ChildTalentChance = 12; // %
        public const int ChildMatureMonths = 16 * 12;

        private static readonly string[] ChildStatKeys =
        {
            "leadership", "might", "intelligence", "politics", "charm",
        };

        private static int[] FatherStats(GameState state,
            string holderOfficerId)
        {
            Officer holder = null;
            if (state != null && state.Data != null)
                state.Data.OfficerById.TryGetValue(
                    holderOfficerId ?? "", out holder);
            if (holder == null || holder.stats == null)
                return new[] { 50, 50, 50, 50, 50 };
            return new[]
            {
                holder.stats.leadership, holder.stats.might,
                holder.stats.intelligence, holder.stats.politics,
                holder.stats.charm,
            };
        }

        private static int[] MotherStats(GameState state,
            SpouseRecord spouse)
        {
            if (IsOfficerSpouse(spouse))
            {
                Officer o = SpouseOfficer(state, spouse);
                int leadership = o != null && o.stats != null
                    ? o.stats.leadership : 50;
                int might = o != null && o.stats != null
                    ? o.stats.might : 50;
                return new[]
                {
                    leadership, might,
                    EffectiveSpouseIntelligence(state, spouse),
                    EffectiveSpousePolitics(state, spouse),
                    EffectiveSpouseCharm(state, spouse),
                };
            }
            int intel = EffectiveSpouseIntelligence(state, spouse);
            int pol = EffectiveSpousePolitics(state, spouse);
            int charm = EffectiveSpouseCharm(state, spouse);
            int house = EffectiveSpouseHousekeeping(state, spouse);
            // 일반 여성은 통솔·무력 기록이 없어 지력·정치·가사에서
            // 유도합니다. 그래서 평균은 낮지만 재능 기회는 같습니다.
            return new[]
            {
                (intel + pol) / 2, (house + charm) / 3,
                intel, pol, charm,
            };
        }

        private static int[] MotherStats(HouseholdServantRecord servant)
        {
            int intel = Math.Min(
                CommonWomanProfile.CommonIntelligenceCap,
                Math.Max(5, servant.Intelligence));
            int pol = Math.Min(CommonWomanProfile.CommonPoliticsCap,
                Math.Max(5, servant.Politics));
            int charm = Math.Min(CommonWomanProfile.CommonCharmCap,
                Math.Max(5, servant.Charm));
            int house = Math.Min(
                CommonWomanProfile.CommonHousekeepingCap,
                Math.Max(5, servant.Housekeeping));
            return new[]
            {
                (intel + pol) / 2, (house + charm) / 3,
                intel, pol, charm,
            };
        }

        private static readonly HistoricalChildDef[] HistoricalChildren =
        {
            new HistoricalChildDef { FatherOfficerId = "cao_cao",
                MotherOfficerId = "bian_furen",
                ChildOfficerId = "cao_pi" },
            new HistoricalChildDef { FatherOfficerId = "cao_pi",
                MotherOfficerId = "zhen_ji",
                ChildOfficerId = "cao_rui" },
            new HistoricalChildDef { FatherOfficerId = "sima_yi",
                MotherOfficerId = "zhang_chunhua",
                ChildOfficerId = "sima_shi" },
            new HistoricalChildDef { FatherOfficerId = "zhou_yu",
                MotherOfficerId = "xiao_qiao",
                ChildOfficerId = "zhou_xun" },
        };

        private static HistoricalChildDef HistoricalChildFor(
            string fatherOfficerId, string motherOfficerId)
        {
            foreach (HistoricalChildDef def in HistoricalChildren)
                if (def.FatherOfficerId == fatherOfficerId &&
                    def.MotherOfficerId == motherOfficerId)
                    return def;
            return null;
        }

        /// <summary>
        /// 역사적 자식 출생 가능 여부. 어머니가 해당 남편과 같은
        /// 세력에서 혼인관계(배우자 기록의 맞이한 장수=남편)일
        /// 때만 가능합니다. 어머니가 다른 남편과 혼인했거나
        /// 세력이 다르면 역사적 자식은 태어나지 않습니다.
        /// 이미 태어난 역사적 자식은 다시 태어나지 않습니다.
        /// </summary>
        public static bool HistoricalChildEligible(GameState state,
            SpouseRecord spouse)
        {
            if (state == null || spouse == null) return false;
            HistoricalChildDef def = HistoricalChildFor(
                spouse.HolderOfficerId, spouse.SpouseOfficerId);
            if (def == null) return false;
            string fatherFaction, motherFaction;
            if (!state.OfficerFaction.TryGetValue(
                    def.FatherOfficerId, out fatherFaction) ||
                !state.OfficerFaction.TryGetValue(
                    def.MotherOfficerId, out motherFaction) ||
                string.IsNullOrEmpty(fatherFaction) ||
                fatherFaction != motherFaction)
                return false;
            foreach (ChildRecord c in state.OfficerChildren)
                if (c != null && c.IsHistorical &&
                    c.HistoricalChildOfficerId == def.ChildOfficerId)
                    return false;
            return true;
        }

        private static ChildRecord RollChild(GameState state,
            string fatherOfficerId, string motherOfficerId,
            string motherNameKo, string motherNameEn,
            string motherRank, int[] motherStats, Random rng,
            HistoricalChildDef historical = null,
            string predeterminedGender = "")
        {
            if (rng == null) rng = new Random();
            int[] father = FatherStats(state, fatherOfficerId);
            var stats = new int[5];
            for (int i = 0; i < 5; i++)
            {
                // 항목별로 부모 중 한 명을 따라갑니다.
                int inherited = rng.Next(2) == 0
                    ? father[i] : motherStats[i];
                int variation = (rng.Next(11) - 5 +
                    rng.Next(11) - 5) / 2;
                stats[i] = Math.Max(5, Math.Min(100,
                    inherited + variation));
            }
            string talent = "";
            if (rng.Next(100) < ChildTalentChance)
            {
                var candidates = new List<int>();
                for (int i = 0; i < 5; i++)
                    if (Math.Max(father[i], motherStats[i]) < 98)
                        candidates.Add(i);
                if (candidates.Count > 0)
                {
                    int idx = candidates[rng.Next(candidates.Count)];
                    int parentBest = Math.Max(father[idx],
                        motherStats[idx]);
                    stats[idx] = Math.Min(100, Math.Max(
                        parentBest + 2 + rng.Next(8),
                        stats[idx] + 6));
                    if (stats[idx] > parentBest)
                        talent = ChildStatKeys[idx];
                }
            }
            var child = new ChildRecord
            {
                FatherOfficerId = fatherOfficerId ?? "",
                MotherOfficerId = motherOfficerId ?? "",
                MotherNameKo = motherNameKo ?? "",
                MotherNameEn = motherNameEn ?? "",
                MotherRank = motherRank ?? "secondary",
                BirthTurn = state != null ? state.TurnCount : 0,
                BirthYear = state != null ? state.Year : 0,
                Leadership = stats[0],
                Might = stats[1],
                Intelligence = stats[2],
                Politics = stats[3],
                Charm = stats[4],
                TalentStat = talent,
                Matured = false,
            };
            child.Potential = (stats[0] + stats[1] + stats[2] +
                stats[3] + stats[4]) / 5;
            // 성별은 임신 시점에 이미 정해져 있습니다. 구버전
            // 저장처럼 미리 정해진 값이 없을 때만 출산 시 정합니다.
            child.Gender = predeterminedGender == "female" ||
                predeterminedGender == "male"
                ? predeterminedGender
                : (rng.Next(2) == 0 ? "male" : "female");
            if (historical != null)
            {
                // 어머니가 해당 남편과 같은 세력에서 혼인관계일
                // 때만 여기 도달합니다. 이름은 역사적 이름으로
                // 고정되고 능력치는 자식 장수 데이터를 씁니다.
                child.IsHistorical = true;
                child.HistoricalChildOfficerId =
                    historical.ChildOfficerId;
                child.Gender = IsFemaleOfficer(
                    historical.ChildOfficerId) ? "female" : "male";
                Officer historicalChild = null;
                if (state != null && state.Data != null)
                    state.Data.OfficerById.TryGetValue(
                        historical.ChildOfficerId,
                        out historicalChild);
                if (historicalChild != null)
                {
                    child.NameKo = historicalChild.name_ko ?? "";
                    child.NameEn = historicalChild.name_en ?? "";
                    child.DefaultNameKo = child.NameKo;
                    child.DefaultNameEn = child.NameEn;
                    if (historicalChild.stats != null)
                    {
                        child.Leadership =
                            historicalChild.stats.leadership;
                        child.Might = historicalChild.stats.might;
                        child.Intelligence =
                            historicalChild.stats.intelligence;
                        child.Politics =
                            historicalChild.stats.politics;
                        child.Charm = historicalChild.stats.charm;
                        child.Potential = (child.Leadership +
                            child.Might + child.Intelligence +
                            child.Politics + child.Charm) / 5;
                        child.TalentStat = "";
                    }
                }
                child.NamingPending = false;
            }
            else
            {
                // 역사적 자식이 아니므로 기본 이름을 제안하고, 유저
                // 세력 자식은 출산 이벤트에서 이름을 바꿀 수 있습니다.
                AssignDefaultChildName(state, child, rng);
                child.NamingPending =
                    IsPlayerHolder(state, fatherOfficerId);
            }
            if (state != null) state.OfficerChildren.Add(child);
            return child;
        }

        private static readonly string[] TwoCharSurnames =
        {
            "사마", "제갈", "하후", "황보", "동방", "남궁", "독고",
            "상관", "공손", "선우", "사손", "태사",
        };

        // 자녀 이름 풀: 당시(후한·삼국) 흔한 인명 글자.
        // 성은 아버지 성을 이어받고 이름만 이 풀에서 무작위로
        // 뽑습니다(한 글자 또는 두 글자 조합, 중복 검사 유지).
        // 영문 표기는 병음식으로 적습니다.
        private static readonly string[,] ChildGivenNames =
        {
            { "준", "Jun" }, { "현", "Xuan" }, { "우", "Yu" },
            { "민", "Min" }, { "서", "Xu" }, { "윤", "Yun" },
            { "재", "Cai" }, { "훈", "Xun" }, { "경", "Jing" },
            { "태", "Tai" }, { "영", "Ying" }, { "수", "Shou" },
            { "원", "Yuan" }, { "호", "Hu" }, { "진", "Zhen" },
            { "승", "Sheng" }, { "량", "Liang" }, { "찬", "Zan" },
            { "범", "Fan" }, { "비", "Bei" }, { "강", "Jiang" },
            { "건", "Jian" }, { "겸", "Qian" }, { "관", "Guan" },
            { "광", "Guang" }, { "규", "Gui" }, { "근", "Jin" },
            { "기", "Ji" }, { "길", "Ji" }, { "남", "Nan" },
            { "단", "Dan" }, { "달", "Da" }, { "덕", "De" },
            { "도", "Dao" }, { "동", "Dong" }, { "란", "Lan" },
            { "령", "Ling" }, { "룡", "Long" }, { "류", "Liu" },
            { "림", "Lin" }, { "만", "Man" }, { "명", "Ming" },
            { "무", "Wu" }, { "문", "Wen" }, { "미", "Mi" },
            { "백", "Bai" }, { "병", "Bing" }, { "봉", "Feng" },
            { "산", "Shan" }, { "상", "Shang" }, { "석", "Shi" },
            { "선", "Shan" }, { "성", "Cheng" }, { "세", "Shi" },
            { "소", "Shao" }, { "송", "Song" }, { "순", "Shun" },
            { "숭", "Chong" }, { "신", "Xin" }, { "심", "Shen" },
            { "아", "Ya" }, { "안", "An" }, { "양", "Yang" },
            { "언", "Yan" }, { "여", "Lu" }, { "연", "Yan" },
            { "예", "Yi" }, { "옥", "Yu" }, { "온", "Wen" },
            { "완", "Wan" }, { "용", "Yong" }, { "운", "Yun" },
            { "웅", "Xiong" }, { "위", "Wei" }, { "유", "Yu" },
            { "은", "Yin" }, { "의", "Yi" }, { "익", "Yi" },
            { "인", "Ren" }, { "일", "Yi" }, { "자", "Zi" },
            { "장", "Zhang" }, { "전", "Tian" }, { "정", "Ding" },
            { "제", "Ji" }, { "조", "Zhao" }, { "종", "Zhong" },
            { "주", "Zhou" }, { "중", "Zhong" }, { "지", "Zhi" },
            { "직", "Zhi" }, { "창", "Chang" }, { "채", "Cai" },
            { "천", "Tian" }, { "철", "Che" }, { "청", "Qing" },
            { "초", "Chu" }, { "총", "Cong" }, { "추", "Qiu" },
            { "춘", "Chun" }, { "충", "Zhong" }, { "치", "Zhi" },
            { "친", "Qin" }, { "탁", "Zhuo" }, { "탄", "Tan" },
            { "택", "Ze" }, { "통", "Tong" }, { "평", "Ping" },
            { "포", "Po" }, { "표", "Biao" }, { "풍", "Feng" },
            { "필", "Bi" }, { "하", "Xia" }, { "학", "Xue" },
            { "한", "Han" }, { "함", "Xian" }, { "항", "Kang" },
            { "해", "Hai" }, { "향", "Xiang" }, { "헌", "Xian" },
            { "형", "Heng" }, { "혜", "Hui" }, { "홍", "Hong" },
            { "화", "Hua" }, { "환", "Huan" }, { "활", "Huo" },
            { "황", "Huang" }, { "회", "Hui" }, { "효", "Xiao" },
            { "후", "Hou" }, { "휘", "Hui" }, { "휴", "Xiu" },
            { "흥", "Xing" }, { "희", "Xi" },
            { "권", "Quan" }, { "책", "Ce" }, { "숙", "Su" },
            { "욱", "Xu" }, { "돈", "Dun" }, { "포", "Bu" },
            { "료", "Liao" }, { "개", "Gai" }, { "방", "Fang" },
            { "엄", "Yan" }, { "습", "Xi" }, { "녕", "Ning" },
        };

        /// <summary>자녀 기본 이름: 성은 아버지 성을 이어받고
        /// (복성 사마·제갈 등 포함), 이름은 당시 흔한 인명
        /// 풀에서 무작위로 뽑습니다.</summary>
        private static void AssignDefaultChildName(GameState state,
            ChildRecord child, Random rng)
        {
            Officer father = null;
            if (state != null && state.Data != null)
                state.Data.OfficerById.TryGetValue(
                    child.FatherOfficerId ?? "", out father);
            string surnameKo = "김";
            string surnameEn = "Kim";
            if (father != null && !string.IsNullOrEmpty(father.name_ko))
            {
                surnameKo = father.name_ko.Substring(0, 1);
                foreach (string two in TwoCharSurnames)
                    if (father.name_ko.StartsWith(two) &&
                        father.name_ko.Length > 2)
                        surnameKo = two;
            }
            if (father != null && !string.IsNullOrEmpty(father.name_en))
                surnameEn = father.name_en.Split(' ')[0];
            for (int attempt = 0; attempt < 24; attempt++)
            {
                int first = rng.Next(ChildGivenNames.GetLength(0));
                string givenKo = ChildGivenNames[first, 0];
                string givenEn = ChildGivenNames[first, 1];
                if (rng.Next(2) == 0)
                {
                    int second = rng.Next(
                        ChildGivenNames.GetLength(0));
                    givenKo += ChildGivenNames[second, 0];
                    givenEn += ChildGivenNames[second, 1]
                        .ToLowerInvariant();
                }
                string nameKo = surnameKo + givenKo;
                bool duplicate = false;
                if (state != null && state.Data != null)
                    foreach (Officer o in state.Data.Officers)
                        if (o != null && o.name_ko == nameKo)
                        { duplicate = true; break; }
                if (!duplicate && state != null)
                    foreach (ChildRecord c in state.OfficerChildren)
                        if (c != null && c != child &&
                            c.NameKo == nameKo)
                        { duplicate = true; break; }
                child.DefaultNameKo = nameKo;
                child.DefaultNameEn = surnameEn + " " + givenEn;
                if (!duplicate) break;
            }
            child.NameKo = child.DefaultNameKo;
            child.NameEn = child.DefaultNameEn;
        }

        public static string ChildDisplayName(ChildRecord child)
        {
            if (child == null) return "";
            string name = L.IsEnglish ? child.NameEn : child.NameKo;
            if (!string.IsNullOrEmpty(name)) return name;
            return L.IsEnglish
                ? child.DefaultNameEn ?? "" : child.DefaultNameKo ?? "";
        }

        /// <summary>유저 이름 입력을 기다리는 첫 자식(없으면 null).</summary>
        public static ChildRecord PendingNamingChild(GameState state)
        {
            if (state == null) return null;
            foreach (ChildRecord c in state.OfficerChildren)
                if (c != null && c.NamingPending && !c.IsHistorical)
                    return c;
            return null;
        }

        /// <summary>
        /// 출산 이벤트에서 유저가 정한 이름으로 확정합니다.
        /// 입력이 비면 기본 이름 제안을 그대로 씁니다.
        /// </summary>
        public static string ConfirmChildName(GameState state,
            ChildRecord child, string input)
        {
            if (state == null || child == null) return "";
            string trimmed = (input ?? "").Trim();
            if (!child.IsHistorical && trimmed.Length > 0)
            {
                if (trimmed.Length > 12)
                    trimmed = trimmed.Substring(0, 12);
                child.NameKo = trimmed;
                child.NameEn = trimmed;
            }
            else if (string.IsNullOrEmpty(child.NameKo))
            {
                child.NameKo = child.DefaultNameKo;
                child.NameEn = child.DefaultNameEn;
            }
            child.NamingPending = false;
            string msg = L.F("child_named",
                ChildDisplayName(child));
            state.AddLog(msg);
            return msg;
        }

        public static ChildRecord RegisterChild(GameState state,
            SpouseRecord spouse, Random rng)
        {
            if (spouse == null) return null;
            string nameKo = spouse.SpouseNameKo ?? "";
            string nameEn = spouse.SpouseNameEn ?? "";
            Officer mother = SpouseOfficer(state, spouse);
            if (mother != null)
            {
                nameKo = mother.name_ko ?? nameKo;
                nameEn = mother.name_en ?? nameEn;
            }
            // 역사적 자식은 어머니가 해당 남편과 같은 세력에서
            // 혼인관계일 때만 태어납니다. 어머니가 다른 무장과
            // 혼인관계여서 임신한 경우 역사적 자식은 막히지만,
            // 현재 남편과의 일반 자녀는 그대로 태어납니다.
            HistoricalChildDef historical =
                HistoricalChildEligible(state, spouse)
                    ? HistoricalChildFor(spouse.HolderOfficerId,
                        spouse.SpouseOfficerId)
                    : null;
            return RollChild(state, spouse.HolderOfficerId,
                spouse.SpouseOfficerId, nameKo, nameEn, spouse.Rank,
                MotherStats(state, spouse), rng, historical,
                spouse.HeirGender);
        }

        public static ChildRecord RegisterChild(GameState state,
            HouseholdServantRecord servant, Random rng)
        {
            if (servant == null) return null;
            return RollChild(state, servant.HolderOfficerId, "",
                servant.NameKo, servant.NameEn, "servant",
                MotherStats(servant), rng, null, servant.HeirGender);
        }

        public static List<ChildRecord> ChildrenRecordsOf(
            GameState state, string fatherOfficerId)
        {
            var result = new List<ChildRecord>();
            if (state == null || string.IsNullOrEmpty(fatherOfficerId))
                return result;
            foreach (ChildRecord c in state.OfficerChildren)
                if (c != null && c.FatherOfficerId == fatherOfficerId)
                    result.Add(c);
            return result;
        }

        /// <summary>성장한 자식 중 잠재력이 가장 높은 후계 후보.</summary>
        public static ChildRecord BestMatureChild(GameState state,
            string fatherOfficerId)
        {
            ChildRecord best = null;
            foreach (ChildRecord c in
                     ChildrenRecordsOf(state, fatherOfficerId))
                if (c.Matured &&
                    (best == null || c.Potential > best.Potential))
                    best = c;
            return best;
        }

        /// <summary>
        /// 자식 예상 능력치를 실제 장수 능력치 구조로 변환합니다.
        /// 후계 후보가 장수로 등장할 때 이 값을 그대로 씁니다.
        /// </summary>
        public static OfficerStats ChildOfficerStats(ChildRecord child)
        {
            if (child == null) return new OfficerStats();
            return new OfficerStats
            {
                leadership = child.Leadership,
                might = child.Might,
                intelligence = child.Intelligence,
                politics = child.Politics,
                charm = child.Charm,
            };
        }

        public static string ChildGenderName(ChildRecord child)
        {
            return L.Get(child != null && child.Gender == "female"
                ? "child_gender_female" : "child_gender_male");
        }

        /// <summary>
        /// 성장한 자식을 신무장 장수 데이터로 등록합니다. 남성/
        /// 여성 모두 가능하며, 여성 신무장은 여성 장수 목록에도
        /// 등록되어 혼인관계 등 기존 규칙을 그대로 따릅니다.
        /// </summary>
        // 신무장 가상 초상화 풀(남/여 각 120종). 자녀가 장성해
        // 신무장이 되면 가장 적게 쓰인 얼굴부터 배정해 같은
        // 얼굴이 몰리지 않게 재사용합니다.
        public const int VirtualPortraitPoolSize = 120;

        public static string ChildVirtualPortraitId(
            GameState state, ChildRecord child)
        {
            if (child == null || child.IsHistorical) return "";
            if (!string.IsNullOrEmpty(child.PortraitId))
                return child.PortraitId;
            string prefix = child.Gender == "female"
                ? "female_" : "male_";
            var used = new int[VirtualPortraitPoolSize];
            if (state != null && state.Data != null)
                foreach (Officer o in state.Data.Officers)
                {
                    if (o == null ||
                        string.IsNullOrEmpty(o.portrait_id) ||
                        !o.portrait_id.StartsWith(prefix))
                        continue;
                    int n;
                    if (int.TryParse(o.portrait_id.Substring(
                            prefix.Length), out n) &&
                        n >= 1 && n <= VirtualPortraitPoolSize)
                        used[n - 1]++;
                }
            int hash = 17;
            string key = (child.FatherOfficerId ?? "") + "|" +
                child.BirthTurn + "|" + (child.NameKo ?? "");
            foreach (char c in key) hash = hash * 31 + c;
            int start = (hash & 0x7fffffff) %
                VirtualPortraitPoolSize;
            int best = start;
            for (int i = 0; i < VirtualPortraitPoolSize; i++)
            {
                int idx = (start + i) % VirtualPortraitPoolSize;
                if (used[idx] < used[best]) best = idx;
            }
            return prefix + (best + 1).ToString("00");
        }

        public static Officer EnsureChildOfficer(GameState state,
            ChildRecord child)
        {
            if (state == null || state.Data == null || child == null)
                return null;
            if (string.IsNullOrEmpty(child.OfficerId))
            {
                if (child.IsHistorical &&
                    !string.IsNullOrEmpty(
                        child.HistoricalChildOfficerId))
                    child.OfficerId = child.HistoricalChildOfficerId;
                else
                {
                    string baseId = "child_" +
                        child.FatherOfficerId + "_" + child.BirthTurn;
                    string id = baseId;
                    int suffix = 1;
                    while (state.Data.OfficerById.ContainsKey(id))
                        id = baseId + "_" + (++suffix);
                    child.OfficerId = id;
                }
            }
            Officer officer;
            if (!state.Data.OfficerById.TryGetValue(
                    child.OfficerId, out officer))
            {
                string fatherFaction;
                state.OfficerFaction.TryGetValue(
                    child.FatherOfficerId ?? "", out fatherFaction);
                officer = new Officer
                {
                    id = child.OfficerId,
                    name_ko = child.NameKo ?? "",
                    name_en = child.NameEn ?? "",
                    name_hanja = "",
                    courtesy_ko = "",
                    courtesy_en = "",
                    faction = fatherFaction ?? "",
                    birth = child.BirthYear,
                    death = 0,
                    portrait_id = ChildVirtualPortraitId(
                        state, child),
                    stats = ChildOfficerStats(child),
                };
                state.Data.Officers.Add(officer);
                state.Data.OfficerById[officer.id] = officer;
            }
            if (string.IsNullOrEmpty(officer.portrait_id) &&
                !child.IsHistorical)
                officer.portrait_id = ChildVirtualPortraitId(
                    state, child);
            if (!child.IsHistorical)
                child.PortraitId = officer.portrait_id ?? "";
            if (child.Gender == "female")
                FemaleOfficerIds.Add(child.OfficerId);
            return officer;
        }

        /// <summary>
        /// 새 게임 시작 시 이전 게임의 동적 신무장(child_*)을
        /// 데이터에서 제거합니다. 불러오기에서는 저장 기록으로
        /// 다시 등록됩니다.
        /// </summary>
        public static void ClearDynamicChildOfficers(GameData data)
        {
            if (data == null) return;
            if (data.Officers != null)
                data.Officers.RemoveAll(o => o != null &&
                    !string.IsNullOrEmpty(o.id) &&
                    (o.id.StartsWith("child_") ||
                     o.id.StartsWith("custom_")));
            var remove = new List<string>();
            foreach (string id in data.OfficerById.Keys)
                if (id.StartsWith("child_") ||
                    id.StartsWith("custom_")) remove.Add(id);
            foreach (string id in remove)
            {
                data.OfficerById.Remove(id);
                FemaleOfficerIds.Remove(id);
            }
        }

        public static string ChildStatName(string statKey)
        {
            return L.Get("stat_" + (statKey ?? ""));
        }

        public static int ChildStatValue(ChildRecord child,
            string statKey)
        {
            if (child == null) return 0;
            switch (statKey)
            {
                case "leadership": return child.Leadership;
                case "might": return child.Might;
                case "intelligence": return child.Intelligence;
                case "politics": return child.Politics;
                case "charm": return child.Charm;
                default: return 0;
            }
        }

        public static string ChildStatsText(ChildRecord child)
        {
            if (child == null) return "";
            return L.F("child_stats_short", child.Leadership,
                child.Might, child.Intelligence, child.Politics,
                child.Charm);
        }

        private static string ChildBirthSuffix(ChildRecord child)
        {
            if (child == null) return "";
            string suffix = " " + L.F("child_inherited_stats",
                ChildDisplayName(child), ChildGenderName(child),
                ChildStatsText(child));
            if (child.IsHistorical)
                suffix += " " + L.Get("child_historical_born");
            if (!string.IsNullOrEmpty(child.TalentStat))
                suffix += " " + L.F("child_talent",
                    ChildStatName(child.TalentStat),
                    ChildStatValue(child, child.TalentStat));
            return suffix;
        }

        /// <summary>장수 종합 능력 점수(혼인 후보 추천용).</summary>
        public static int OfficerAbilityScore(Officer o)
        {
            if (o == null || o.stats == null) return 0;
            int best = Math.Max(o.stats.leadership,
                Math.Max(o.stats.might,
                    Math.Max(o.stats.intelligence,
                        Math.Max(o.stats.politics,
                            o.stats.charm))));
            return o.stats.leadership + o.stats.might +
                o.stats.intelligence + o.stats.politics +
                o.stats.charm + best;
        }

        // 남편/아버지 -> 부인/성인 딸 매핑. 고유 대사가 있으면
        // LineKey를 지정하고, 없으면 범용 대사를 씁니다.
        private static readonly FamousSpouseDef[] FamousSpouses =
        {
            // 부인
            Def("sun_ce", "wife", "da_qiao", null,
                "marriage_scene_line_da_qiao"),
            Def("zhou_yu", "wife", "xiao_qiao", null,
                "marriage_scene_line_xiao_qiao"),
            Def("lu_bu", "wife", "diao_chan", null,
                "marriage_scene_line_diao_chan"),
            Def("dong_zhuo", "wife", "diao_chan", null,
                "marriage_scene_line_diao_chan"),
            Def("qin_yilu", "wife", null, "marriage_scene_name_du",
                "marriage_scene_line_du"),
            Def("zhang_ji", "wife", null, "marriage_scene_name_zou",
                null),
            Def("cao_cao", "wife", "bian_furen", null,
                "marriage_scene_line_bian"),
            Def("yuan_xi", "wife", "zhen_ji", null,
                "marriage_scene_line_zhen_ji"),
            Def("cao_pi", "wife", "zhen_ji", null,
                "marriage_scene_line_zhen_ji"),
            Def("meng_huo", "wife", "zhu_rong", null, null),
            Def("zhao_ang", "wife", "wang_yi", null, null),
            Def("sima_yi", "wife", "zhang_chunhua", null, null),
            Def("liu_bei", "wife", "lady_sun", null, null),
            Def("quan_cong", "wife", "sun_luban", null, null),
            Def("sima_zhao", "wife", "wang_yuanji", null, null),
            Def("sima_shi", "wife", "yang_huiyu", null, null),
            Def("liu_shan", "wife", "empress_zhang_2", null, null),
            // 성인 딸
            Def("cai_yong", "daughter", "cai_yan", null,
                "marriage_scene_line_cai_yan"),
            Def("xin_pi", "daughter", "xin_xianying", null, null),
            Def("ma_teng", "daughter", "ma_yunlu", null, null),
            Def("sun_quan", "daughter", "sun_luban", null, null),
            Def("sun_jian", "daughter", "lady_sun", null, null),
            Def("cao_cao", "daughter", "cao_jie", null, null),
            Def("zhang_fei", "daughter", "empress_zhang_2", null,
                null),
            Def("jia_chong", "daughter", "jia_nanfeng", null, null),
            Def("wang_yun", "daughter", "diao_chan", null,
                "marriage_scene_line_diao_chan"),
        };

        private static FamousSpouseDef Def(string origin, string kind,
            string spouseId, string nameKey, string lineKey)
        {
            return new FamousSpouseDef
            {
                OriginOfficerId = origin,
                Kind = kind,
                SpouseOfficerId = spouseId ?? "",
                SpouseNameKey = nameKey ?? "",
                LineKey = lineKey ?? "marriage_scene_line_generic",
            };
        }

        /// <summary>
        /// 원래 가문 장수와 종류로 유명 여성 정의를 찾습니다.
        /// 표에 없어도 원래 가문 장수 본인이 여성 장수면 본인으로
        /// 연출합니다(모든 여성 장수 일반화).
        /// </summary>
        public static FamousSpouseDef FamousSpouseFor(
            string originOfficerId, string kind)
        {
            if (string.IsNullOrEmpty(originOfficerId) ||
                (kind != "wife" && kind != "daughter"))
                return null;
            foreach (FamousSpouseDef def in FamousSpouses)
                if (def.OriginOfficerId == originOfficerId &&
                    def.Kind == kind)
                    return def;
            if (IsFemaleOfficer(originOfficerId))
                return Def(originOfficerId, kind, originOfficerId,
                    null, null);
            return null;
        }

        /// <summary>연출에 표시할 여성 이름.</summary>
        public static string SceneSpouseName(GameState state,
            PendingMarriageScene scene)
        {
            if (scene == null) return "";
            Officer o;
            if (state != null && state.Data != null &&
                !string.IsNullOrEmpty(scene.SpouseOfficerId) &&
                state.Data.OfficerById.TryGetValue(
                    scene.SpouseOfficerId, out o))
                return L.Name(o);
            return !string.IsNullOrEmpty(scene.SpouseNameKey)
                ? L.Get(scene.SpouseNameKey) : "";
        }

        /// <summary>
        /// 혼인관계가 성립한 유명 여성의 특별 연출을 한 번만
        /// 대기열에 넣습니다. 맞이한 쪽이나 원래 가문 쪽이 플레이어
        /// 세력이면 팝업으로, 아니면 로그 한 줄로만 남깁니다.
        /// </summary>
        private static void TryQueueFamousScene(GameState state,
            SpouseRecord record)
        {
            if (state == null || record == null) return;
            FamousSpouseDef def = FamousSpouseFor(
                record.OriginOfficerId, record.Kind);
            if (def == null) return;
            string key = !string.IsNullOrEmpty(def.SpouseOfficerId)
                ? def.SpouseOfficerId : def.SpouseNameKey;
            if (string.IsNullOrEmpty(key) ||
                state.ShownMarriageScenes.Contains(key))
                return;
            // 팝업 표시 전 저장/불러오기가 있어도 중복되지 않게
            // 대기열에 넣는 시점에 발생 기록을 남깁니다.
            state.ShownMarriageScenes.Add(key);
            var scene = new PendingMarriageScene
            {
                SpouseOfficerId = def.SpouseOfficerId ?? "",
                SpouseNameKey = def.SpouseNameKey ?? "",
                LineKey = def.LineKey ??
                    "marriage_scene_line_generic",
                HolderOfficerId = record.HolderOfficerId,
                OriginOfficerId = record.OriginOfficerId,
                Kind = record.Kind,
                Rank = record.Rank,
                Turn = state.TurnCount,
            };
            string holderFaction;
            string originFaction;
            state.OfficerFaction.TryGetValue(
                record.HolderOfficerId ?? "", out holderFaction);
            state.OfficerFaction.TryGetValue(
                record.OriginOfficerId ?? "", out originFaction);
            bool playerInvolved =
                holderFaction == state.PlayerFactionId ||
                originFaction == state.PlayerFactionId ||
                record.OriginFactionId == state.PlayerFactionId;
            string line = L.Get(scene.LineKey);
            state.AddLog(L.F("marriage_scene_log",
                SceneSpouseName(state, scene), line));
            if (playerInvolved)
                state.PendingMarriageScenes.Add(scene);
        }

        public static List<SpouseRecord> SpousesOf(GameState state,
            string holderOfficerId)
        {
            var result = new List<SpouseRecord>();
            if (state == null || string.IsNullOrEmpty(holderOfficerId))
                return result;
            foreach (SpouseRecord r in state.OfficerSpouses)
                if (r != null && r.HolderOfficerId == holderOfficerId)
                    result.Add(r);
            result.Sort((a, b) =>
                (a.Rank == "primary" ? 0 : 1).CompareTo(
                    b.Rank == "primary" ? 0 : 1));
            return result;
        }

        public static SpouseRecord PrimaryOf(GameState state,
            string holderOfficerId)
        {
            foreach (SpouseRecord r in SpousesOf(state, holderOfficerId))
                if (r.Rank == "primary") return r;
            return null;
        }

        public static bool HasPrimary(GameState state,
            string holderOfficerId)
        {
            return PrimaryOf(state, holderOfficerId) != null;
        }

        public static string RankName(string rank)
        {
            return L.Get(rank == "primary"
                ? "marriage_primary" : "marriage_secondary");
        }

        public static int ChildrenOf(GameState state,
            string holderOfficerId)
        {
            int total = 0;
            foreach (SpouseRecord r in SpousesOf(state, holderOfficerId))
                total += Math.Max(0, r.Children);
            return total;
        }

        private static string OriginName(GameState state,
            SpouseRecord r)
        {
            Officer o;
            if (state != null && state.Data != null &&
                state.Data.OfficerById.TryGetValue(
                    r.OriginOfficerId ?? "", out o))
                return L.Name(o);
            // 일반 손님 집안 등 장수 데이터에 없는 원래 집안 이름
            return L.IsEnglish
                ? (r.OriginNameEn ?? "") : (r.OriginNameKo ?? "");
        }

        public static string SpouseDisplayName(GameState state,
            SpouseRecord r)
        {
            Officer spouse;
            if (state != null && state.Data != null &&
                !string.IsNullOrEmpty(r.SpouseOfficerId) &&
                state.Data.OfficerById.TryGetValue(
                    r.SpouseOfficerId, out spouse))
                return L.Name(spouse);
            return L.IsEnglish
                ? (r.SpouseNameEn ?? "") : (r.SpouseNameKo ?? "");
        }

        /// <summary>장수 상세에 표시할 배우자 상태 한 줄(없으면 빈 문자열).</summary>
        public static string SummaryFor(GameState state, string officerId)
        {
            if (state == null || string.IsNullOrEmpty(officerId))
                return "";
            var parts = new List<string>();
            foreach (SpouseRecord r in SpousesOf(state, officerId))
            {
                string displayName = SpouseDisplayName(state, r);
                string spouseName = !string.IsNullOrEmpty(displayName)
                    ? displayName + " " : "";
                string status = spouseName +
                    L.F("marriage_spouse_status",
                        OriginName(state, r),
                        SpyStakeDuel.FamilyKindName(r.Kind),
                        RankName(r.Rank), Math.Max(0, r.Children));
                if (IsOfficerSpouse(r))
                    status += " " + L.F("officer_spouse_stats_short",
                        EffectiveSpouseCharm(state, r),
                        EffectiveSpouseIntelligence(state, r),
                        EffectiveSpousePolitics(state, r),
                        EffectiveSpouseHousekeeping(state, r));
                else if (r.Charm > 0)
                    status += " " + L.F("common_woman_stats_short",
                        EffectiveSpouseCharm(state, r),
                        EffectiveSpouseIntelligence(state, r),
                        EffectiveSpousePolitics(state, r),
                        EffectiveSpouseHousekeeping(state, r));
                parts.Add(status);
            }
            // 원래 가문 쪽 장수에게는 가족이 누구와 혼인관계인지 표시
            foreach (SpouseRecord r in state.OfficerSpouses)
            {
                if (r == null || r.OriginOfficerId != officerId ||
                    r.HolderOfficerId == officerId) continue;
                Officer holder;
                string holderName = state.Data != null &&
                    state.Data.OfficerById.TryGetValue(
                        r.HolderOfficerId ?? "", out holder)
                    ? L.Name(holder) : "";
                parts.Add(L.F("marriage_family_married_status",
                    SpyStakeDuel.FamilyKindName(r.Kind), holderName,
                    RankName(r.Rank)));
            }
            foreach (InLawRelationRecord rel in
                     InLawRelationsOf(state, officerId))
            {
                string otherId = rel.OfficerAId == officerId
                    ? rel.OfficerBId : rel.OfficerAId;
                Officer other;
                string otherName = state.Data != null &&
                    state.Data.OfficerById.TryGetValue(
                        otherId ?? "", out other)
                    ? L.Name(other) : "";
                string womanName = L.IsEnglish
                    ? rel.WomanNameEn : rel.WomanNameKo;
                parts.Add(L.F("inlaw_status", otherName, womanName,
                    RankName(rel.Rank)));
            }
            foreach (HouseholdServantRecord sv in
                     ServantsOf(state, officerId))
            {
                string name = L.IsEnglish ? sv.NameEn : sv.NameKo;
                parts.Add(L.F("servant_status", name,
                    L.Get(sv.Duty == "kitchen"
                        ? "servant_duty_kitchen" : "servant_duty_yard"),
                    sv.Housekeeping));
            }
            var childRecords = ChildrenRecordsOf(state, officerId);
            if (childRecords.Count > 0)
            {
                ChildRecord best = childRecords[0];
                int talentCount = 0;
                foreach (ChildRecord c in childRecords)
                {
                    if (c.Potential > best.Potential) best = c;
                    if (!string.IsNullOrEmpty(c.TalentStat))
                        talentCount++;
                }
                string childSummary = L.F("child_family_summary",
                    childRecords.Count, ChildDisplayName(best),
                    best.Potential, ChildStatsText(best));
                if (talentCount > 0)
                    childSummary += " " + L.F(
                        "child_family_talent_count", talentCount);
                parts.Add(childSummary);
            }
            return string.Join(" / ", parts.ToArray());
        }

        public static List<HouseholdServantRecord> ServantsOf(
            GameState state, string holderOfficerId)
        {
            var result = new List<HouseholdServantRecord>();
            if (state == null || string.IsNullOrEmpty(holderOfficerId))
                return result;
            foreach (HouseholdServantRecord sv in state.OfficerServants)
                if (sv != null && sv.HolderOfficerId == holderOfficerId)
                    result.Add(sv);
            return result;
        }

        /// <summary>
        /// 부인/성인 딸(kind)을 holder 장수의 혼인관계로 맞이합니다.
        /// rank가 primary인데 기존 정실이 있으면 기존 정실은 측실로
        /// 내려가고 그 가문 관계와 세력 관계에 페널티가 붙습니다.
        /// 반환값은 결과 문장에 붙일 설명입니다.
        /// </summary>
        private static string ReplacePrimaryIfNeeded(GameState state,
            string holderOfficerId, string rank)
        {
            if (rank != "primary") return "";
            SpouseRecord old = PrimaryOf(state, holderOfficerId);
            if (old == null) return "";
            old.Rank = "secondary";
            // 정실 교체 페널티: 기존 가문 관계와 세력 관계 악화
            if (!string.IsNullOrEmpty(old.OriginOfficerId))
                state.OfficerFamilyBond[old.OriginOfficerId] =
                    Math.Max(-100, Math.Min(100,
                        SpyStakeDuel.FamilyBondOf(state,
                            old.OriginOfficerId) - 15));
            string holderFaction;
            if (state.OfficerFaction.TryGetValue(
                    holderOfficerId, out holderFaction) &&
                !string.IsNullOrEmpty(old.OriginFactionId))
                state.AddRelation(holderFaction,
                    old.OriginFactionId, -10);
            return "\n" + L.F("marriage_primary_replaced",
                OriginName(state, old),
                SpyStakeDuel.FamilyKindName(old.Kind));
        }

        public static string Marry(GameState state, string holderOfficerId,
            string originOfficerId, string originFactionId, string kind,
            string rank, bool queueFamousScene = true)
        {
            if (state == null ||
                string.IsNullOrEmpty(holderOfficerId) ||
                string.IsNullOrEmpty(originOfficerId) ||
                (kind != "wife" && kind != "daughter"))
                return "";
            foreach (SpouseRecord existing in state.OfficerSpouses)
                if (existing != null &&
                    existing.HolderOfficerId == holderOfficerId &&
                    existing.OriginOfficerId == originOfficerId &&
                    existing.Kind == kind)
                    return ""; // 이미 혼인관계

            if (rank != "primary") rank = "secondary";
            string note = ReplacePrimaryIfNeeded(state,
                holderOfficerId, rank);
            FamousSpouseDef famous = FamousSpouseFor(
                originOfficerId, kind);
            // 게임 안에서 태어나 장성한 딸이면 그 신무장 본인을
            // 배우자로 기록합니다(초상화·능력치 재사용).
            ChildRecord adultDaughter = kind == "daughter"
                ? AdultDaughterChild(state, originOfficerId) : null;
            var record = new SpouseRecord
            {
                HolderOfficerId = holderOfficerId,
                OriginOfficerId = originOfficerId,
                SpouseOfficerId = famous != null &&
                    !string.IsNullOrEmpty(famous.SpouseOfficerId)
                    ? famous.SpouseOfficerId
                    : adultDaughter != null
                        ? adultDaughter.OfficerId ?? "" : "",
                SpouseNameKo = adultDaughter != null
                    ? adultDaughter.NameKo ?? "" : "",
                SpouseNameEn = adultDaughter != null
                    ? adultDaughter.NameEn ?? "" : "",
                OriginFactionId = originFactionId ?? "",
                Kind = kind,
                Rank = rank,
                SinceTurn = state.TurnCount,
                Children = 0,
            };
            // 여성 무장 배우자는 장수 데이터 능력치에 하한을 보장해
            // 기록합니다(랜덤 일반 여성보다 하한이 높음).
            if (IsOfficerSpouse(record))
            {
                record.Charm = EffectiveSpouseCharm(state, record);
                record.Intelligence =
                    EffectiveSpouseIntelligence(state, record);
                record.Politics =
                    EffectiveSpousePolitics(state, record);
                record.Housekeeping =
                    EffectiveSpouseHousekeeping(state, record);
            }
            state.OfficerSpouses.Add(record);
            if (queueFamousScene) TryQueueFamousScene(state, record);
            return note;
        }

        /// <summary>
        /// 여성 장수가 아닌 일반 여성(주점 도박에서 크게 물린 일반
        /// 손님의 아내/성인 딸)을 holder 장수의 혼인관계로 맞이합니다.
        /// 무명/일반 장수도 이 경로로 아내를 구할 수 있습니다. 정실/
        /// 측실 규칙은 기존과 같고, 유명 여성 눈물 연출은 뜨지 않으며
        /// 가문 수치와 화면 밖 자식(후계) 이벤트로만 반영됩니다.
        /// </summary>
        public static string MarryCommon(GameState state,
            string holderOfficerId, string kind, string rank,
            string spouseNameKo, string spouseNameEn,
            string originNameKo, string originNameEn)
        {
            return MarryCommon(state, holderOfficerId, kind, rank,
                spouseNameKo, spouseNameEn, originNameKo, originNameEn,
                null);
        }

        public static string MarryCommon(GameState state,
            string holderOfficerId, string kind, string rank,
            string spouseNameKo, string spouseNameEn,
            string originNameKo, string originNameEn,
            CommonWomanProfile profile)
        {
            if (state == null ||
                string.IsNullOrEmpty(holderOfficerId) ||
                (kind != "wife" && kind != "daughter" && kind != "hostess") ||
                (string.IsNullOrEmpty(spouseNameKo) &&
                 string.IsNullOrEmpty(spouseNameEn)))
                return "";
            foreach (SpouseRecord existing in state.OfficerSpouses)
                if (existing != null &&
                    existing.HolderOfficerId == holderOfficerId &&
                    existing.SpouseNameKo == (spouseNameKo ?? "") &&
                    existing.SpouseNameEn == (spouseNameEn ?? "") &&
                    existing.Kind == kind)
                    return ""; // 이미 혼인관계
            if (rank != "primary") rank = "secondary";
            string note = ReplacePrimaryIfNeeded(state,
                holderOfficerId, rank);
            state.OfficerSpouses.Add(new SpouseRecord
            {
                HolderOfficerId = holderOfficerId,
                OriginOfficerId = "",
                SpouseOfficerId = "",
                SpouseNameKo = spouseNameKo ?? "",
                SpouseNameEn = spouseNameEn ?? "",
                OriginNameKo = originNameKo ?? "",
                OriginNameEn = originNameEn ?? "",
                OriginFactionId = "",
                Kind = kind,
                Rank = rank,
                SinceTurn = state.TurnCount,
                Children = 0,
                FaceSeed = profile != null ? profile.FaceSeed : 0,
                Charm = profile != null ? profile.Charm : 0,
                Intelligence = profile != null
                    ? profile.Intelligence : 0,
                Politics = profile != null ? profile.Politics : 0,
                Housekeeping = profile != null
                    ? profile.Housekeeping : 0,
            });
            return note;
        }

        /// <summary>
        /// 일반 여성을 하녀(가사 담당)로 둡니다. 가사 능력치가
        /// 높으면 부엌, 아니면 마당 담당이 되며 가문 수치에 소폭
        /// 반영됩니다. 성적 묘사 없이 가사 담당 상태로만 기록합니다.
        /// </summary>
        public static OfficerStats CandidateStats(HouseholdServantRecord sv)
        {
            return new OfficerStats
            {
                leadership = Math.Max(1,(sv.Housekeeping + sv.Charm)/2),
                might = Math.Max(1,sv.Housekeeping/2),
                intelligence = Math.Max(1,sv.Intelligence),
                politics = Math.Max(1,sv.Politics),
                charm = Math.Max(1,sv.Charm)
            };
        }

        public static int ApprovalChance(HouseholdServantRecord sv)
        {
            var stats = CandidateStats(sv);
            return Math.Max(10,Math.Min(90,(stats.leadership+stats.might+
                stats.intelligence+stats.politics+stats.charm)/5));
        }

        public static HouseholdServantRecord HouseholdProfile(GameState s, SpouseRecord sp)
        {
            return new HouseholdServantRecord {
                HolderOfficerId=sp.HolderOfficerId, OfficerId=sp.SpouseOfficerId,
                OriginId=sp.OriginOfficerId, OriginFaction=sp.OriginFactionId,
                Arranged=sp.ArrangedByOfficerId, Children=sp.Children,
                NameKo=string.IsNullOrEmpty(sp.SpouseNameKo) ? SpouseDisplayName(s,sp) : sp.SpouseNameKo,
                NameEn=sp.SpouseNameEn, OriginNameKo=sp.OriginNameKo, OriginNameEn=sp.OriginNameEn,
                Kind=sp.Kind, FaceSeed=sp.FaceSeed, SinceTurn=sp.SinceTurn,
                Charm=EffectiveSpouseCharm(s,sp), Intelligence=EffectiveSpouseIntelligence(s,sp),
                Politics=EffectiveSpousePolitics(s,sp), Housekeeping=EffectiveSpouseHousekeeping(s,sp),
                LastHeirAttemptTurn=sp.LastHeirAttemptTurn, HeirDueTurn=sp.HeirDueTurn
            };
        }

        public static string ChooseHouseholdRole(GameState s, string id,
            HouseholdServantRecord sv, SpouseRecord sp, string role, System.Random rng)
        {
            if (sp != null)
            {
                if (sp.HolderOfficerId!=id || !s.OfficerSpouses.Contains(sp)) return "이미 변경된 인물입니다.";
                sv=HouseholdProfile(s,sp);
            }
            else if (sv==null || sv.HolderOfficerId!=id || !s.OfficerServants.Contains(sv))
                return "이미 자택을 떠난 인물입니다.";
            if (sv.HeirDueTurn >= 0) return "자손 잇기 결과를 기다리는 중입니다.";
            string name = ServantDisplayName(sv);
            string message;
            if (role == "primary" || role == "secondary")
            {
                if (role=="primary")
                {
                    foreach (var other in SpousesOf(s,id))
                    {
                        if (other.Rank!="primary" || other==sp) continue;
                        if (sp!=null && OfficerLife.Affinity(s,id,sp.SpouseOfficerId)>30)
                        {
                            other.Rank="secondary";
                            continue;
                        }
                        other.Rank="secondary";
                        OfficerLife.AddAffinity(s,id,other.SpouseOfficerId,-40);
                        if (OfficerLife.Affinity(s,id,other.SpouseOfficerId)>30)
                            continue;
                        foreach (ChildRecord child in ChildrenRecordsOf(s,id))
                        {
                            if (child.MotherNameKo!=other.SpouseNameKo ||
                                child.Matured || !string.IsNullOrEmpty(child.OfficerId) &&
                                s.OfficerFaction.ContainsKey(child.OfficerId))
                                continue;
                            Officer officer=EnsureChildOfficer(s,child);
                            if (officer==null) continue;
                            s.OfficerCity.Remove(officer.id);
                            s.OfficerFaction.Remove(officer.id);
                        }
                        other.Rank="secondary";
                        s.OfficerSpouses.Remove(other);
                    }
                }
                if (sp!=null)
                {
                    sp.Rank=role;
                    return name+" · "+RankName(role)+"로 변경했습니다.";
                }
                s.OfficerSpouses.Add(new SpouseRecord {
                    SpouseOfficerId=sv.OfficerId, OriginOfficerId=sv.OriginId,
                    OriginFactionId=sv.OriginFaction, ArrangedByOfficerId=sv.Arranged, Children=sv.Children,
                    HolderOfficerId=id, SpouseNameKo=sv.NameKo, SpouseNameEn=sv.NameEn,
                    OriginNameKo=sv.OriginNameKo, OriginNameEn=sv.OriginNameEn,
                    Kind=sv.Kind, Rank=role, FaceSeed=sv.FaceSeed, SinceTurn=s.TurnCount,
                    Charm=sv.Charm, Intelligence=sv.Intelligence, Politics=sv.Politics,
                    Housekeeping=sv.Housekeeping, LastHeirAttemptTurn=sv.LastHeirAttemptTurn
                });
                message = name+" · "+RankName(role)+"로 맞이했습니다.";
            }
            else if (role=="servant" && sp!=null)
            {
                if (!OfficerLife.HasRoom(s,id)) return "하인 정원이 찼습니다.";
                sv.Duty=sv.Housekeeping>=60 ? "kitchen" : "yard";
                s.OfficerServants.Add(sv);
                message=name+" · 하인으로 변경했습니다.";
            }
            else if (role == "recommend")
            {
                if (!string.IsNullOrEmpty(sv.OfficerId) && s.Data.OfficerById.ContainsKey(sv.OfficerId))
                    return "이미 등록된 장수입니다.";
                if (!s.OfficerFaction.TryGetValue(id,out string faction) ||
                    !s.Factions.TryGetValue(faction,out FactionState court) || !court.Alive ||
                    court.Def == null || string.IsNullOrEmpty(court.RulerOfficerId) ||
                    s.CitiesOf(faction).Count == 0) return "추천할 군주와 소속 도시가 필요합니다.";
                var abroad = new List<CityState>();
                foreach (var city in s.Cities.Values)
                    if (city.OwnerFactionId != faction && city.OwnerFactionId != "Neutral" &&
                        !string.IsNullOrEmpty(city.OwnerFactionId) &&
                        s.Factions.TryGetValue(city.OwnerFactionId,out FactionState other) && other.Alive)
                        abroad.Add(city);
                bool accepted = court.RulerOfficerId == id || rng.Next(100)<ApprovalChance(sv);
                if (!accepted && abroad.Count == 0) return "타국 도시가 없어 추천이 보류되었습니다.";
                Officer officer = s.RegisterCustomOfficer(name,"female",s.Year-24,
                    CandidateStats(sv),accepted ? faction : "");
                if (officer == null) return "장수 등록에 실패했습니다.";
                officer.household_seed = sv.FaceSeed;
                officer.housekeeping = sv.Housekeeping;
                if (accepted) message = name+" · 군주가 추천을 받아들여 장수로 임명했습니다.";
                else
                {
                    var city = abroad[rng.Next(abroad.Count)];
                    officer.free_home = city.Id;
                    message = name+" · 추천이 거절되어 "+L.Name(city.Def)+"의 재야 장수로 떠났습니다.";
                }
            }
            else return "";
            if (sp!=null) s.OfficerSpouses.Remove(sp);
            else s.OfficerServants.Remove(sv);
            s.AddLog(message);
            return message;
        }

        public static string TakeCommonAsServant(GameState state,
            string holderOfficerId, string kind,
            string nameKo, string nameEn,
            string originNameKo, string originNameEn,
            CommonWomanProfile profile)
        {
            if (state == null ||
                string.IsNullOrEmpty(holderOfficerId) ||
                (kind != "wife" && kind != "daughter" && kind != "hostess"))
                return "";
            if (!OfficerLife.HasRoom(state,holderOfficerId)) return "자택 정원 초과";
            foreach (HouseholdServantRecord existing in
                     state.OfficerServants)
                if (existing != null &&
                    existing.HolderOfficerId == holderOfficerId &&
                    existing.NameKo == (nameKo ?? "") &&
                    existing.NameEn == (nameEn ?? "") &&
                    existing.Kind == kind)
                    return "";
            var record = new HouseholdServantRecord
            {
                HolderOfficerId = holderOfficerId,
                NameKo = nameKo ?? "",
                NameEn = nameEn ?? "",
                OriginNameKo = originNameKo ?? "",
                OriginNameEn = originNameEn ?? "",
                Kind = kind,
                Duty = profile != null && profile.Housekeeping >= 60
                    ? "kitchen" : "yard",
                SinceTurn = state.TurnCount,
                FaceSeed = profile != null ? profile.FaceSeed : 0,
                Charm = profile != null ? profile.Charm : 0,
                Intelligence = profile != null
                    ? profile.Intelligence : 0,
                Politics = profile != null ? profile.Politics : 0,
                Housekeeping = profile != null
                    ? profile.Housekeeping : 0,
            };
            state.OfficerServants.Add(record);
            // 가문이 정돈돼 맞이한 장수의 충성도가 소폭 오릅니다.
            state.AddLoyalty(holderOfficerId, 1);
            return L.Get(record.Duty == "kitchen"
                ? "servant_duty_kitchen" : "servant_duty_yard");
        }

        /// <summary>
        /// 포로/도박으로 빼앗은 가문 부인·성인 딸을 하인(가사
        /// 담당)으로 둡니다. 비성적 가사 상태로만 기록합니다.
        /// </summary>
        public static string TakeCapturedAsServant(GameState state,
            string holderOfficerId, string originOfficerId,
            string kind, Random rng)
        {
            Officer origin = null;
            if (state != null && state.Data != null)
                state.Data.OfficerById.TryGetValue(
                    originOfficerId ?? "", out origin);
            string originKo = origin != null ? origin.name_ko : "";
            string originEn = origin != null ? origin.name_en : "";
            string kindKo = kind == "wife" ? "부인" : "딸";
            string kindEn = kind == "wife" ? "wife" : "daughter";
            return TakeCommonAsServant(state, holderOfficerId, kind,
                originKo + " 가문 " + kindKo,
                originEn + "'s " + kindEn,
                originKo, originEn,
                CommonWomanProfile.Roll(rng));
        }

        private static bool AlreadyMarried(GameState state,
            string originOfficerId, string kind)
        {
            foreach (SpouseRecord r in state.OfficerSpouses)
                if (r != null && r.OriginOfficerId == originOfficerId &&
                    r.Kind == kind)
                    return true;
            return false;
        }

        /// <summary>
        /// 적장을 포로로 잡았거나(source=prisoner) 세력을 멸망시켰을 때
        /// (source=faction_fall) 그 가문의 부인/성인 딸 혼인관계 이벤트를
        /// 확률로 발생시킵니다. 플레이어 세력이 잡았으면 선택 대기열에,
        /// AI 세력이 잡았으면 수치로 즉시 선택합니다.
        /// </summary>
        public static bool TryQueueCaptureEvent(GameState state,
            string captorFactionId, string originOfficerId,
            string originFactionId, string source, Random rng)
        {
            if (state == null || rng == null ||
                string.IsNullOrEmpty(captorFactionId) ||
                string.IsNullOrEmpty(originOfficerId) ||
                captorFactionId == originFactionId ||
                captorFactionId == "Neutral")
                return false;
            FactionState captor;
            if (!state.Factions.TryGetValue(captorFactionId, out captor) ||
                !captor.Alive)
                return false;
            Officer holder = state.RulerOf(captorFactionId);
            Officer origin;
            if (holder == null || holder.id == originOfficerId ||
                state.DeadOfficers.Contains(holder.id) ||
                state.PrisonerOf.ContainsKey(holder.id) ||
                state.Data == null ||
                !state.Data.OfficerById.TryGetValue(originOfficerId,
                    out origin) ||
                state.OfficerFamilyHeldBy.ContainsKey(originOfficerId))
                return false;
            int age = state.AgeOf(origin);
            bool wifeEligible = (age < 0 || age >= 20) &&
                !AlreadyMarried(state, originOfficerId, "wife");
            bool daughterEligible = age >= 36 &&
                !AlreadyMarried(state, originOfficerId, "daughter");
            if (!wifeEligible && !daughterEligible) return false;
            foreach (PendingCaptureMarriage p in
                     state.PendingCaptureMarriages)
                if (p != null && p.OriginOfficerId == originOfficerId)
                    return false;
            // 정해진 발생 확률: 세력 크기와 무관하게 같습니다.
            // 소국이 배우자를 더 얻는 것은 약탈·전투 같은 행위를
            // 더 자주 하기 때문이지 확률 보너스 때문이 아닙니다.
            int chance = source == "faction_fall" ? 70 : 30;
            if (rng.Next(100) >= chance) return false;
            string kind = wifeEligible && daughterEligible
                ? (rng.Next(100) < 60 ? "wife" : "daughter")
                : (wifeEligible ? "wife" : "daughter");
            var ev = new PendingCaptureMarriage
            {
                CaptorFactionId = captorFactionId,
                HolderOfficerId = holder.id,
                OriginOfficerId = originOfficerId,
                OriginFactionId = originFactionId ?? "",
                Kind = kind,
                Source = source ?? "prisoner",
                Turn = state.TurnCount,
            };
            if (captorFactionId == state.PlayerFactionId)
            {
                state.PendingCaptureMarriages.Add(ev);
                string msg = L.F("capture_marriage_alert",
                    L.Name(origin),
                    SpyStakeDuel.FamilyKindName(kind));
                state.AddLog(msg);
                state.Alerts.Add(msg);
            }
            else
            {
                ResolveCaptureEvent(state, ev, AiCaptureChoice(state, ev, rng),
                    rng);
            }
            return true;
        }

        private static string AiCaptureChoice(GameState state,
            PendingCaptureMarriage ev, Random rng)
        {
            FactionState origin;
            bool originAlive = state.Factions.TryGetValue(
                ev.OriginFactionId ?? "", out origin) && origin.Alive;
            int relation = state.GetRelation(ev.CaptorFactionId,
                ev.OriginFactionId);
            int roll = rng.Next(100);
            // 신뢰도 낮은 인물은 부인/딸을 정실·측실·하인으로
            // 빼앗는 선택을 훨씬 자주 합니다(여포급 부인 65%·
            // 딸 77%). 신뢰도 높으면 대부분 석방/몸값으로 갑니다.
            int seizeChance = state.FamilySeizeChance(
                ev.HolderOfficerId, ev.Kind);
            if (roll < seizeChance)
            {
                int sub = rng.Next(100);
                // 처 없는 장수는 정실로, 정실이 있어도 측실로
                // 들이는 경우가 많습니다.
                if (HasPrimary(state, ev.HolderOfficerId))
                    return sub < 70 ? "marry_secondary" : "servant";
                if (sub < 60) return "marry_primary";
                return sub < 92 ? "marry_secondary" : "servant";
            }
            int rest = roll - seizeChance;
            int restTotal = Math.Max(1, 100 - seizeChance);
            if (originAlive && origin.Gold >=
                    SpyStakeDuel.FamilyRansomAmount(ev.Kind) &&
                rest < restTotal * 35 / 100)
                return "ransom";
            if (originAlive && relation > -30 &&
                rest < restTotal * 80 / 100)
                return "release";
            return "hold";
        }

        public static string CaptureEventDescription(GameState state,
            PendingCaptureMarriage ev)
        {
            if (state == null || ev == null) return "";
            Officer origin = null;
            Officer holder = null;
            if (state.Data != null)
            {
                state.Data.OfficerById.TryGetValue(
                    ev.OriginOfficerId ?? "", out origin);
                state.Data.OfficerById.TryGetValue(
                    ev.HolderOfficerId ?? "", out holder);
            }
            string sourceText = L.Get(ev.Source == "faction_fall"
                ? "capture_marriage_source_fall"
                : "capture_marriage_source_prisoner");
            return L.F("capture_marriage_desc", sourceText,
                origin != null ? L.Name(origin) : "",
                SpyStakeDuel.FamilyKindName(ev.Kind),
                holder != null ? L.Name(holder) : "",
                ev.Kind == "wife"
                    ? L.Get("capture_marriage_wife_warning") : "");
        }

        /// <summary>
        /// 포로/멸망 혼인관계 이벤트 해결:
        /// marry_primary·marry_secondary(정실/측실 혼인관계) /
        /// release(석방) / ransom(몸값) / hold(의탁 유지).
        /// 몸값이 부족하면 이벤트를 대기열에 남기고 안내만 반환합니다.
        /// </summary>
        public static string ResolveCaptureEvent(GameState state,
            PendingCaptureMarriage ev, string choice, Random rng)
        {
            if (state == null || ev == null) return "";
            Officer origin = null;
            Officer holder = null;
            if (state.Data != null)
            {
                state.Data.OfficerById.TryGetValue(
                    ev.OriginOfficerId ?? "", out origin);
                state.Data.OfficerById.TryGetValue(
                    ev.HolderOfficerId ?? "", out holder);
            }
            string originName = origin != null ? L.Name(origin) : "";
            string holderName = holder != null ? L.Name(holder)
                : state.FactionName(ev.CaptorFactionId);
            string kindName = SpyStakeDuel.FamilyKindName(ev.Kind);
            string msg;

            if (choice == "ransom")
            {
                int amount = SpyStakeDuel.FamilyRansomAmount(ev.Kind);
                FactionState originFaction;
                FactionState captorFaction;
                if (!state.Factions.TryGetValue(
                        ev.OriginFactionId ?? "", out originFaction) ||
                    !originFaction.Alive || originFaction.Gold < amount)
                    return L.F("stake_family_ransom_no_gold",
                        state.FactionName(ev.OriginFactionId), amount);
                originFaction.Gold -= amount;
                if (state.Factions.TryGetValue(ev.CaptorFactionId,
                        out captorFaction))
                    captorFaction.Gold += amount;
                AdjustFamilyBond(state, ev.OriginOfficerId, 5);
                state.AddRelation(ev.CaptorFactionId,
                    ev.OriginFactionId, 5);
                msg = L.F("stake_family_ransom_paid",
                    state.FactionName(ev.OriginFactionId), amount,
                    originName, kindName);
            }
            else if (choice == "marry_primary" ||
                     choice == "marry_secondary")
            {
                string rank = choice == "marry_primary"
                    ? "primary" : "secondary";
                string note = Marry(state, ev.HolderOfficerId,
                    ev.OriginOfficerId, ev.OriginFactionId, ev.Kind, rank);
                bool wife = ev.Kind == "wife";
                // 유부녀인 경우 원래 남편/가문의 원한이 크게 남고
                // 세력 관계와 (귀순해 있으면) 충성도가 크게 나빠집니다.
                AdjustFamilyBond(state, ev.OriginOfficerId,
                    wife ? -25 : -10);
                state.AddRelation(ev.CaptorFactionId,
                    ev.OriginFactionId, wife ? -25 : -10);
                state.OfficerGrudgeFaction[ev.OriginOfficerId] =
                    ev.CaptorFactionId;
                state.OfficerGrudge[ev.OriginOfficerId] = Math.Max(
                    state.GrudgeOf(ev.OriginOfficerId), wife ? 45 : 25);
                string originCurrentFaction;
                if (state.OfficerFaction.TryGetValue(
                        ev.OriginOfficerId, out originCurrentFaction) &&
                    originCurrentFaction == ev.CaptorFactionId)
                    state.AddLoyalty(ev.OriginOfficerId, wife ? -15 : -8);
                state.AddLoyalty(ev.HolderOfficerId, 2);
                msg = L.F("stake_family_married", holderName, originName,
                    kindName, RankName(rank)) + note;
                if (wife)
                    msg += "\n" + L.F("capture_marriage_wife_grudge",
                        originName);
            }
            else if (choice == "servant" && OfficerLife.HasRoom(state,ev.HolderOfficerId))
            {
                string duty = TakeCapturedAsServant(state,
                    ev.HolderOfficerId, ev.OriginOfficerId, ev.Kind,
                    rng);
                bool wife = ev.Kind == "wife";
                AdjustFamilyBond(state, ev.OriginOfficerId,
                    wife ? -20 : -8);
                state.AddRelation(ev.CaptorFactionId,
                    ev.OriginFactionId, wife ? -20 : -8);
                state.OfficerGrudgeFaction[ev.OriginOfficerId] =
                    ev.CaptorFactionId;
                state.OfficerGrudge[ev.OriginOfficerId] = Math.Max(
                    state.GrudgeOf(ev.OriginOfficerId),
                    wife ? 40 : 25);
                state.AddPairGrudge(ev.OriginOfficerId,
                    ev.HolderOfficerId, 30);
                state.AddTrust(ev.HolderOfficerId, -5);
                msg = L.F("capture_family_servant", holderName,
                    originName, kindName, duty);
            }
            else if (choice == "hold")
            {
                state.OfficerFamilyHeldBy[ev.OriginOfficerId] =
                    ev.CaptorFactionId;
                state.OfficerFamilyHostageKind[ev.OriginOfficerId] =
                    ev.Kind;
                state.OfficerFamilyHostageSinceTurn[ev.OriginOfficerId] =
                    state.TurnCount;
                AdjustFamilyBond(state, ev.OriginOfficerId, -10);
                state.AddRelation(ev.CaptorFactionId,
                    ev.OriginFactionId, -10);
                msg = L.F("stake_family_held",
                    state.FactionName(ev.CaptorFactionId), originName,
                    kindName);
            }
            else // release
            {
                AdjustFamilyBond(state, ev.OriginOfficerId, 15);
                state.AddRelation(ev.CaptorFactionId,
                    ev.OriginFactionId, 10);
                msg = L.F("stake_family_released",
                    state.FactionName(ev.CaptorFactionId), originName,
                    kindName);
            }
            state.PendingCaptureMarriages.Remove(ev);
            state.AddLog(msg);
            if (ev.CaptorFactionId == state.PlayerFactionId)
                state.Alerts.Add(msg);
            return msg;
        }

        private static void AdjustFamilyBond(GameState state,
            string officerId, int delta)
        {
            state.OfficerFamilyBond[officerId] =
                Math.Max(-100, Math.Min(100,
                    SpyStakeDuel.FamilyBondOf(state, officerId) + delta));
        }

        // ---------- 과부 혼인관계 이벤트 ----------
        // 배우자가 있는 장수가 전쟁/병/자연사 등 특정 사유로 사망하면
        // 그 부인(정실/측실)이 과부가 됩니다. 같은 세력 군주는 측실
        // (또는 기존 규칙 안에서 정실)로 들일 수 있고, 대안으로
        // 가문으로 돌려보내기(위로금), 의탁 유지, 같은 세력 다른
        // 장수에게 혼인 제안이 있습니다. 같은 세력이므로 석방은
        // 없습니다. 성적 묘사 없이 가문 관계·평판 수치로만 처리합니다.

        public const int WidowReturnCost = 200;

        private static readonly string[] WidowSurnameKo =
        {
            "왕", "이", "장", "유", "진", "양", "황", "주", "오", "서",
            "손", "호", "곽", "하", "고", "임", "나", "정", "사", "송",
        };

        private static readonly string[] WidowSurnameEn =
        {
            "Wang", "Li", "Zhang", "Liu", "Chen", "Yang", "Huang",
            "Zhou", "Wu", "Xu", "Sun", "Hu", "Guo", "He", "Gao",
            "Lin", "Luo", "Zheng", "Xie", "Song",
        };

        private static int StableHash(string s)
        {
            int h = 17;
            if (s != null)
                foreach (char c in s) h = h * 31 + c;
            return h & 0x7fffffff;
        }

        /// <summary>
        /// 장수 사망 시 과부 혼인관계 이벤트를 발생시킵니다. 사망
        /// 처리와 후계자 선정이 끝난 뒤 호출하세요. 플레이어 세력이면
        /// 선택 대기열에 넣고, AI 세력이면 수치로 즉시 선택합니다.
        /// 맞이할 군주가 없으면(세력 멸망 등) 배우자 기록만 정리합니다.
        /// </summary>
        public static void OnOfficerDeath(GameState state,
            string deadOfficerId, string factionId, string cause,
            Random rng)
        {
            if (state == null ||
                string.IsNullOrEmpty(deadOfficerId)) return;
            if (rng == null) rng = new Random();
            List<SpouseRecord> records = SpousesOf(state, deadOfficerId);
            FactionState faction;
            Officer ruler = null;
            bool canEvent =
                !string.IsNullOrEmpty(factionId) &&
                factionId != "Neutral" &&
                state.Factions.TryGetValue(factionId, out faction) &&
                faction.Alive &&
                (ruler = state.RulerOf(factionId)) != null &&
                ruler.id != deadOfficerId &&
                !state.DeadOfficers.Contains(ruler.id) &&
                !state.PrisonerOf.ContainsKey(ruler.id);
            if (!canEvent)
            {
                // 맞이할 군주가 없으면 과부 기록을 정리합니다.
                foreach (SpouseRecord r in records)
                    state.OfficerSpouses.Remove(r);
                return;
            }

            var events = new List<PendingWidowMarriage>();
            foreach (SpouseRecord r in records)
            {
                // 배우자 본인이 이미 사망했거나 본인이 군주가 됐으면
                // 혼인관계만 풀고 기록을 정리합니다. 여성 무장 본인은
                // 장수로서 계속 활동합니다.
                if ((!string.IsNullOrEmpty(r.SpouseOfficerId) &&
                     state.DeadOfficers.Contains(r.SpouseOfficerId)) ||
                    r.SpouseOfficerId == ruler.id)
                {
                    state.OfficerSpouses.Remove(r);
                    continue;
                }
                events.Add(new PendingWidowMarriage
                {
                    FactionId = factionId,
                    HolderOfficerId = ruler.id,
                    DeadOfficerId = deadOfficerId,
                    SpouseOfficerId = r.SpouseOfficerId ?? "",
                    SpouseNameKo = r.SpouseNameKo ?? "",
                    SpouseNameEn = r.SpouseNameEn ?? "",
                    RecordKind = r.Kind ?? "",
                    PreviousRank = r.Rank ?? "secondary",
                    Cause = cause ?? "natural",
                    Turn = state.TurnCount,
                    FaceSeed = r.FaceSeed,
                    Charm = r.Charm,
                    Intelligence = r.Intelligence,
                    Politics = r.Politics,
                    Housekeeping = r.Housekeeping,
                });
            }
            if (events.Count == 0)
            {
                Officer dead;
                int age = state.Data != null &&
                    state.Data.OfficerById.TryGetValue(deadOfficerId,
                        out dead) ? state.AgeOf(dead) : -1;
                FamousSpouseDef famous = FamousSpouseFor(
                    deadOfficerId, "wife");
                if (famous != null &&
                    !AlreadyMarried(state, deadOfficerId, "wife") &&
                    famous.SpouseOfficerId != ruler.id &&
                    (string.IsNullOrEmpty(famous.SpouseOfficerId) ||
                     !state.DeadOfficers.Contains(
                         famous.SpouseOfficerId)))
                {
                    events.Add(new PendingWidowMarriage
                    {
                        FactionId = factionId,
                        HolderOfficerId = ruler.id,
                        DeadOfficerId = deadOfficerId,
                        SpouseOfficerId =
                            famous.SpouseOfficerId ?? "",
                        PreviousRank = "primary",
                        Cause = cause ?? "natural",
                        Turn = state.TurnCount,
                    });
                }
                else if ((age < 0 || age >= 24) &&
                         StableHash(deadOfficerId) % 100 < 55)
                {
                    // 기록에 없는 일반 부인: 이름과 얼굴/능력치를
                    // 랜덤으로 확정합니다.
                    CommonWomanProfile profile =
                        CommonWomanProfile.Roll(rng);
                    int si = StableHash(deadOfficerId + "|widow") %
                        WidowSurnameKo.Length;
                    events.Add(new PendingWidowMarriage
                    {
                        FactionId = factionId,
                        HolderOfficerId = ruler.id,
                        DeadOfficerId = deadOfficerId,
                        SpouseNameKo = WidowSurnameKo[si] + "씨",
                        SpouseNameEn =
                            "Lady " + WidowSurnameEn[si],
                        PreviousRank = "primary",
                        Cause = cause ?? "natural",
                        Turn = state.TurnCount,
                        FaceSeed = profile.FaceSeed,
                        Charm = profile.Charm,
                        Intelligence = profile.Intelligence,
                        Politics = profile.Politics,
                        Housekeeping = profile.Housekeeping,
                    });
                }
            }

            foreach (PendingWidowMarriage ev in events)
            {
                bool duplicate = false;
                foreach (PendingWidowMarriage p in
                         state.PendingWidowMarriages)
                    if (p != null &&
                        p.DeadOfficerId == ev.DeadOfficerId &&
                        p.SpouseOfficerId == ev.SpouseOfficerId &&
                        p.SpouseNameKo == ev.SpouseNameKo)
                        duplicate = true;
                if (duplicate) continue;
                if (factionId == state.PlayerFactionId)
                {
                    state.PendingWidowMarriages.Add(ev);
                    string msg = L.F("widow_marriage_alert",
                        OfficerName(state, deadOfficerId),
                        WidowDisplayName(state, ev));
                    state.AddLog(msg);
                    state.Alerts.Add(msg);
                }
                else
                {
                    ResolveWidowEvent(state, ev,
                        AiWidowChoice(state, ev, rng), rng);
                }
            }
        }

        private static string OfficerName(GameState state,
            string officerId)
        {
            Officer o;
            return state != null && state.Data != null &&
                state.Data.OfficerById.TryGetValue(officerId ?? "",
                    out o) ? L.Name(o) : "";
        }

        /// <summary>
        /// 과부가 여성 무장 본인인지 여부. 이 경우 그녀는 장수로서
        /// 계속 활동하고, 남편 사망으로 혼인관계만 풀린 상태라
        /// 군주의 측실/정실로 들일 수 있습니다. 일반 부인의 과부
        /// 이벤트와 구분됩니다.
        /// </summary>
        public static bool IsWidowOfficer(PendingWidowMarriage ev)
        {
            return ev != null && IsFemaleOfficer(ev.SpouseOfficerId);
        }

        public static string WidowDisplayName(GameState state,
            PendingWidowMarriage ev)
        {
            if (ev == null) return "";
            string name = OfficerName(state, ev.SpouseOfficerId);
            if (!string.IsNullOrEmpty(name)) return name;
            name = L.IsEnglish ? ev.SpouseNameEn : ev.SpouseNameKo;
            if (!string.IsNullOrEmpty(name)) return name;
            FamousSpouseDef famous = FamousSpouseFor(
                ev.DeadOfficerId, "wife");
            if (famous != null &&
                !string.IsNullOrEmpty(famous.SpouseNameKey))
                return L.Get(famous.SpouseNameKey);
            return L.F("widow_generic_name",
                OfficerName(state, ev.DeadOfficerId));
        }

        private static SpouseRecord FindWidowRecord(GameState state,
            PendingWidowMarriage ev)
        {
            foreach (SpouseRecord r in
                     SpousesOf(state, ev.DeadOfficerId))
            {
                if (!string.IsNullOrEmpty(ev.SpouseOfficerId) &&
                    r.SpouseOfficerId == ev.SpouseOfficerId)
                    return r;
                if (!string.IsNullOrEmpty(ev.SpouseNameKo) &&
                    r.SpouseNameKo == ev.SpouseNameKo &&
                    r.SpouseNameEn == ev.SpouseNameEn)
                    return r;
                if (string.IsNullOrEmpty(ev.SpouseOfficerId) &&
                    string.IsNullOrEmpty(ev.SpouseNameKo) &&
                    r.Kind == ev.RecordKind)
                    return r;
            }
            return null;
        }

        /// <summary>
        /// 과부를 같은 세력 다른 장수에게 혼인 제안할 때의 대상.
        /// 군주 입장에선 능력 좋은 부하에게 혼인시키는 것이 유리하므로
        /// 장수 종합 능력을 가장 크게 보고, 배우자 없음·친밀도·
        /// 공적을 함께 반영해 추천합니다.
        /// </summary>
        public static Officer WidowProposalCandidate(GameState state,
            PendingWidowMarriage ev)
        {
            if (state == null || ev == null) return null;
            Officer best = null;
            int bestScore = int.MinValue;
            foreach (KeyValuePair<string, string> kv in
                     state.OfficerFaction)
            {
                if (kv.Value != ev.FactionId ||
                    kv.Key == ev.HolderOfficerId ||
                    kv.Key == ev.DeadOfficerId ||
                    kv.Key == ev.SpouseOfficerId ||
                    state.DeadOfficers.Contains(kv.Key) ||
                    state.PrisonerOf.ContainsKey(kv.Key))
                    continue;
                Officer o;
                if (state.Data == null ||
                    !state.Data.OfficerById.TryGetValue(kv.Key, out o))
                    continue;
                int score = OfficerAbilityScore(o) +
                    OfficerLife.Affinity(state,
                        ev.HolderOfficerId, kv.Key) +
                    Math.Min(60, state.MeritOf(kv.Key) / 10) +
                    (HasPrimary(state, kv.Key) ? 0 : 60) -
                    SpousesOf(state, kv.Key).Count * 15;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = o;
                }
            }
            return best;
        }

        public static int WidowProposalChance(GameState state,
            PendingWidowMarriage ev, Officer candidate)
        {
            if (state == null || ev == null || candidate == null)
                return 0;
            int charm = ev.Charm;
            Officer spouse;
            if (IsFemaleOfficer(ev.SpouseOfficerId))
            {
                int officerCharm = OfficerSpouseCharmFloor;
                if (state.Data != null &&
                    state.Data.OfficerById.TryGetValue(
                        ev.SpouseOfficerId ?? "", out spouse) &&
                    spouse.stats != null)
                    officerCharm = Math.Max(officerCharm,
                        spouse.stats.charm);
                charm = Math.Max(charm, officerCharm);
            }
            else if (charm > 0)
                charm = Math.Min(
                    CommonWomanProfile.CommonCharmCap, charm);
            int chance = 40 + charm / 5 +
                Math.Max(0, OfficerAbilityScore(candidate) - 300) / 20 +
                OfficerLife.Affinity(state, ev.HolderOfficerId,
                    candidate.id) / 4 +
                (HasPrimary(state, candidate.id) ? -10 : 15);
            return Math.Max(5, Math.Min(90, chance));
        }

        public static string WidowEventDescription(GameState state,
            PendingWidowMarriage ev)
        {
            if (state == null || ev == null) return "";
            string causeText = L.Get(ev.Cause == "war"
                ? "widow_cause_war"
                : ev.Cause == "illness"
                    ? "widow_cause_illness" : "widow_cause_natural");
            Officer candidate = WidowProposalCandidate(state, ev);
            string proposeText = candidate != null
                ? L.F("widow_desc_propose", L.Name(candidate),
                    WidowProposalChance(state, ev, candidate),
                    OfficerAbilityScore(candidate))
                : L.Get("widow_desc_no_candidate");
            string desc = L.F("widow_marriage_desc", causeText,
                OfficerName(state, ev.DeadOfficerId),
                WidowDisplayName(state, ev),
                RankName(ev.PreviousRank),
                OfficerName(state, ev.HolderOfficerId),
                proposeText);
            if (IsWidowOfficer(ev))
                desc += L.F("widow_officer_note",
                    WidowDisplayName(state, ev));
            return desc;
        }

        private static string AiWidowChoice(GameState state,
            PendingWidowMarriage ev, Random rng)
        {
            FactionState faction;
            bool canReturn = state.Factions.TryGetValue(
                    ev.FactionId ?? "", out faction) &&
                faction.Gold >= WidowReturnCost;
            int roll = rng.Next(100);
            if (roll < 25)
                return HasPrimary(state, ev.HolderOfficerId)
                    ? "marry_secondary" : "marry_primary";
            if (canReturn && roll < 55) return "return";
            if (WidowProposalCandidate(state, ev) != null &&
                roll < 80)
                return "propose";
            return "hold";
        }

        private static void AdjustFactionLoyalty(GameState state,
            string factionId, string exceptOfficerId, int delta)
        {
            foreach (KeyValuePair<string, string> kv in
                     state.OfficerFaction)
                if (kv.Value == factionId &&
                    kv.Key != exceptOfficerId)
                    state.AddLoyalty(kv.Key, delta);
        }

        /// <summary>
        /// 과부 혼인관계 이벤트 해결:
        /// marry_primary·marry_secondary(군주가 정실/측실로 들임) /
        /// return(위로금을 주고 가문으로 돌려보내기) /
        /// hold(의탁 유지) / propose(같은 세력 다른 장수에게
        /// 혼인 제안, 거절하면 의탁 유지로 정리).
        /// 위로금이 부족하면 이벤트를 대기열에 남깁니다.
        /// </summary>
        public static string ResolveWidowEvent(GameState state,
            PendingWidowMarriage ev, string choice, Random rng)
        {
            if (state == null || ev == null) return "";
            if (rng == null) rng = new Random();
            string deadName = OfficerName(state, ev.DeadOfficerId);
            string widowName = WidowDisplayName(state, ev);
            string holderName = OfficerName(state,
                ev.HolderOfficerId);
            SpouseRecord record = FindWidowRecord(state, ev);
            string msg;

            if (choice == "return")
            {
                FactionState faction;
                if (!state.Factions.TryGetValue(ev.FactionId ?? "",
                        out faction) ||
                    faction.Gold < WidowReturnCost)
                    return L.F("widow_return_no_gold",
                        WidowReturnCost);
                faction.Gold -= WidowReturnCost;
                if (record != null)
                    state.OfficerSpouses.Remove(record);
                AdjustFamilyBond(state, ev.DeadOfficerId, 15);
                if (record != null &&
                    !string.IsNullOrEmpty(record.OriginFactionId) &&
                    record.OriginFactionId != ev.FactionId)
                    state.AddRelation(ev.FactionId,
                        record.OriginFactionId, 5);
                AdjustFactionLoyalty(state, ev.FactionId,
                    ev.HolderOfficerId, 1);
                msg = L.F("widow_returned", holderName, deadName,
                    widowName, WidowReturnCost);
            }
            else if (choice == "marry_primary" ||
                     choice == "marry_secondary")
            {
                string rank = choice == "marry_primary"
                    ? "primary" : "secondary";
                string note;
                if (record != null)
                {
                    note = ReplacePrimaryIfNeeded(state,
                        ev.HolderOfficerId, rank);
                    record.HolderOfficerId = ev.HolderOfficerId;
                    record.Rank = rank;
                    record.SinceTurn = state.TurnCount;
                    record.HeirDueTurn = -1;
                    record.HeirWillSucceed = false;
                    record.ArrangedByOfficerId = "";
                    TryQueueFamousScene(state, record);
                }
                else if (!string.IsNullOrEmpty(ev.SpouseNameKo) ||
                         !string.IsNullOrEmpty(ev.SpouseNameEn))
                {
                    var profile = new CommonWomanProfile
                    {
                        FaceSeed = ev.FaceSeed,
                        Charm = ev.Charm,
                        Intelligence = ev.Intelligence,
                        Politics = ev.Politics,
                        Housekeeping = ev.Housekeeping,
                    };
                    note = MarryCommon(state, ev.HolderOfficerId,
                        "wife", rank, ev.SpouseNameKo,
                        ev.SpouseNameEn, deadName, deadName, profile);
                }
                else
                {
                    note = Marry(state, ev.HolderOfficerId,
                        ev.DeadOfficerId, ev.FactionId, "wife", rank);
                }
                // 전사한 부하의 과부를 들이는 것은 평판이 소폭
                // 떨어지고 가문 관계도 나빠집니다.
                AdjustFamilyBond(state, ev.DeadOfficerId, -10);
                AdjustFactionLoyalty(state, ev.FactionId,
                    ev.HolderOfficerId, -1);
                msg = L.F("widow_married", holderName, deadName,
                    widowName, RankName(rank)) + note;
            }
            else if (choice == "propose")
            {
                Officer candidate = WidowProposalCandidate(state, ev);
                if (candidate == null)
                {
                    msg = L.F("widow_propose_no_candidate",
                        widowName);
                    // 후보가 없으면 의탁 유지로 정리합니다.
                    if (record != null)
                        state.OfficerSpouses.Remove(record);
                    state.OfficerFamilyHeldBy[ev.DeadOfficerId] =
                        ev.FactionId;
                    state.OfficerFamilyHostageKind[
                        ev.DeadOfficerId] = "wife";
                    state.OfficerFamilyHostageSinceTurn[
                        ev.DeadOfficerId] = state.TurnCount;
                }
                else if (rng.Next(100) <
                         WidowProposalChance(state, ev, candidate))
                {
                    string rank = HasPrimary(state, candidate.id)
                        ? "secondary" : "primary";
                    if (record != null)
                    {
                        record.HolderOfficerId = candidate.id;
                        record.Rank = rank;
                        record.SinceTurn = state.TurnCount;
                        record.HeirDueTurn = -1;
                        record.HeirWillSucceed = false;
                        record.ArrangedByOfficerId =
                            ev.HolderOfficerId;
                    }
                    else if (!string.IsNullOrEmpty(
                                 ev.SpouseNameKo) ||
                             !string.IsNullOrEmpty(
                                 ev.SpouseNameEn))
                    {
                        var profile = new CommonWomanProfile
                        {
                            FaceSeed = ev.FaceSeed,
                            Charm = ev.Charm,
                            Intelligence = ev.Intelligence,
                            Politics = ev.Politics,
                            Housekeeping = ev.Housekeeping,
                        };
                        MarryCommon(state, candidate.id, "wife",
                            rank, ev.SpouseNameKo, ev.SpouseNameEn,
                            deadName, deadName, profile);
                        SpouseRecord created = null;
                        foreach (SpouseRecord r in
                                 SpousesOf(state, candidate.id))
                            if (r.SpouseNameKo == ev.SpouseNameKo)
                                created = r;
                        if (created != null)
                            created.ArrangedByOfficerId =
                                ev.HolderOfficerId;
                    }
                    else
                    {
                        Marry(state, candidate.id, ev.DeadOfficerId,
                            ev.FactionId, "wife", rank, false);
                        foreach (SpouseRecord r in
                                 SpousesOf(state, candidate.id))
                            if (r.OriginOfficerId ==
                                ev.DeadOfficerId)
                                r.ArrangedByOfficerId =
                                    ev.HolderOfficerId;
                    }
                    // 군주와 상대 장수 사이에 인척 관계가 생깁니다.
                    state.OfficerInLawRelations.Add(
                        new InLawRelationRecord
                        {
                            OfficerAId = ev.HolderOfficerId,
                            OfficerBId = candidate.id,
                            WomanNameKo = ev.SpouseNameKo ?? "",
                            WomanNameEn = ev.SpouseNameEn ?? "",
                            Rank = rank,
                            SinceTurn = state.TurnCount,
                        });
                    OfficerLife.AddAffinity(state,
                        ev.HolderOfficerId, candidate.id, 20);
                    state.AddLoyalty(candidate.id, 4);
                    AdjustFamilyBond(state, ev.DeadOfficerId, 5);
                    msg = L.F("widow_propose_accepted", holderName,
                        widowName, L.Name(candidate),
                        RankName(rank));
                }
                else
                {
                    if (record != null)
                        state.OfficerSpouses.Remove(record);
                    state.OfficerFamilyHeldBy[ev.DeadOfficerId] =
                        ev.FactionId;
                    state.OfficerFamilyHostageKind[
                        ev.DeadOfficerId] = "wife";
                    state.OfficerFamilyHostageSinceTurn[
                        ev.DeadOfficerId] = state.TurnCount;
                    AdjustFamilyBond(state, ev.DeadOfficerId, -5);
                    msg = L.F("widow_propose_refused",
                        L.Name(candidate), widowName);
                }
            }
            else // hold: 의탁 유지
            {
                if (record != null)
                    state.OfficerSpouses.Remove(record);
                state.OfficerFamilyHeldBy[ev.DeadOfficerId] =
                    ev.FactionId;
                state.OfficerFamilyHostageKind[ev.DeadOfficerId] =
                    "wife";
                state.OfficerFamilyHostageSinceTurn[
                    ev.DeadOfficerId] = state.TurnCount;
                AdjustFamilyBond(state, ev.DeadOfficerId, -5);
                msg = L.F("widow_held", holderName, deadName,
                    widowName);
            }
            state.PendingWidowMarriages.Remove(ev);
            state.AddLog(msg);
            if (ev.FactionId == state.PlayerFactionId)
                state.Alerts.Add(msg);
            return msg;
        }




        // ---------- 친밀도 기반 혼인 제안 ----------
        // 신무장/일반무장도 부인을 얻을 수 있는 경로입니다. 딸이 있는
        // 무장과 친밀도를 100 이상 쌓으면 성인 딸에게 혼인을 제안할
        // 수 있고, 확률로 성립합니다. 실패하면 친밀도가 떨어지고
        // 쿨다운이 붙습니다. 성적 묘사 없이 가문 관계 수치로만
        // 처리하며, 합의된 혼인이라 유명 여성 눈물 연출은 뜨지
        // 않습니다.

        /// <summary>
        /// 성인 딸 보유 판정. 유명 여성 매핑(예: 채옹의 딸 채염)이
        /// 있으면 그 딸이 살아 있는 한 보유로 보고, 없으면 나이
        /// 36세 이상 장수 중 id 해시로 결정적으로 일부만 보유로
        /// 봅니다. 이미 그 딸이 누군가와 혼인관계이거나 가족 담보로
        /// 잡혀 있으면 보유로 보지 않습니다.
        /// </summary>
        /// <summary>
        /// 게임 안에서 태어난 딸 중 16세 이상이고 아직 혼인관계가
        /// 아닌 딸. 있으면 그 딸이 세력 내 혼인 대상이 됩니다.
        /// </summary>
        public static ChildRecord AdultDaughterChild(GameState state,
            string fatherId)
        {
            if (state == null || string.IsNullOrEmpty(fatherId))
                return null;
            foreach (ChildRecord c in state.OfficerChildren)
            {
                if (c == null || c.FatherOfficerId != fatherId ||
                    c.Gender != "female" ||
                    state.TurnCount - c.BirthTurn <
                        ChildMatureMonths)
                    continue;
                bool married = false;
                foreach (SpouseRecord r in state.OfficerSpouses)
                    if (r != null && r.Kind == "daughter" &&
                        ((!string.IsNullOrEmpty(c.OfficerId) &&
                          r.SpouseOfficerId == c.OfficerId) ||
                         (r.OriginOfficerId == fatherId &&
                          !string.IsNullOrEmpty(c.NameKo) &&
                          r.SpouseNameKo == c.NameKo)))
                    {
                        married = true;
                        break;
                    }
                if (!married) return c;
            }
            return null;
        }

        public static bool HasAdultDaughter(GameState state,
            Officer father)
        {
            if (state == null || father == null ||
                state.OfficerFamilyHeldBy.ContainsKey(father.id))
                return false;
            if (AdultDaughterChild(state, father.id) != null)
                return true;
            if (AlreadyMarried(state, father.id, "daughter"))
                return false;
            FamousSpouseDef famous = FamousSpouseFor(father.id,
                "daughter");
            if (famous != null)
                return string.IsNullOrEmpty(famous.SpouseOfficerId) ||
                    !state.DeadOfficers.Contains(
                        famous.SpouseOfficerId);
            if (state.AgeOf(father) < 36) return false;
            int h = 0;
            foreach (char c in father.id) h = h * 31 + c;
            return Math.Abs(h % 100) < 55;
        }

        /// <summary>제안 대상 성인 딸의 표시 이름.</summary>
        public static string DaughterDisplayName(GameState state,
            Officer father)
        {
            if (state == null || father == null) return "";
            ChildRecord child = AdultDaughterChild(state, father.id);
            if (child != null) return ChildDisplayName(child);
            FamousSpouseDef famous = FamousSpouseFor(father.id,
                "daughter");
            Officer daughter;
            if (famous != null && state.Data != null &&
                !string.IsNullOrEmpty(famous.SpouseOfficerId) &&
                state.Data.OfficerById.TryGetValue(
                    famous.SpouseOfficerId, out daughter))
                return L.Name(daughter);
            return L.F("affinity_marriage_daughter_of", L.Name(father));
        }

        private static string ProposalKey(string suitorId,
            string fatherId)
        {
            return suitorId + "|" + fatherId;
        }

        public static int MarriageProposalCooldownLeft(GameState state,
            string suitorId, string fatherId)
        {
            int until;
            if (state == null || !state.MarriageProposalCooldownUntil
                    .TryGetValue(ProposalKey(suitorId, fatherId),
                        out until))
                return 0;
            return Math.Max(0, until - state.TurnCount);
        }

        /// <summary>
        /// 친밀도 혼인 제안 가능 여부. 청혼 장수는 신무장/일반무장
        /// 누구든 가능하고, 상대는 딸이 있는 무장이어야 하며
        /// 친밀도 100 이상과 쿨다운 종료가 필요합니다.
        /// </summary>
        public static bool CanProposeMarriage(GameState state,
            string suitorId, string fatherId)
        {
            if (state == null || state.Data == null ||
                string.IsNullOrEmpty(suitorId) ||
                string.IsNullOrEmpty(fatherId) ||
                suitorId == fatherId)
                return false;
            Officer suitor;
            Officer father;
            if (!state.Data.OfficerById.TryGetValue(suitorId,
                    out suitor) ||
                !state.Data.OfficerById.TryGetValue(fatherId,
                    out father) ||
                state.DeadOfficers.Contains(suitorId) ||
                state.DeadOfficers.Contains(fatherId) ||
                state.PrisonerOf.ContainsKey(suitorId) ||
                state.PrisonerOf.ContainsKey(fatherId))
                return false;
            return HasAdultDaughter(state, father) &&
                OfficerLife.Affinity(state, suitorId, fatherId) >=
                    MarriageProposalThresholdFor(state, suitorId,
                        fatherId) &&
                MarriageProposalCooldownLeft(state, suitorId,
                    fatherId) <= 0;
        }

        /// <summary>
        /// 혼인 제안 친밀도 기준. 같은 세력 안에서는 가문끼리
        /// 아는 사이로 보고 기준을 낮춥니다(50). 타 세력은 100.
        /// </summary>
        public static int MarriageProposalThresholdFor(GameState state,
            string suitorId, string fatherId)
        {
            string suitorFaction;
            string fatherFaction;
            if (state != null &&
                state.OfficerFaction.TryGetValue(suitorId ?? "",
                    out suitorFaction) &&
                state.OfficerFaction.TryGetValue(fatherId ?? "",
                    out fatherFaction) &&
                !string.IsNullOrEmpty(suitorFaction) &&
                suitorFaction == fatherFaction)
                return AffinityMarriageThreshold / 2;
            return AffinityMarriageThreshold;
        }

        /// <summary>혼인 제안 성립 확률(%). 친밀도 초과분·매력·가문 관계·같은 세력 보정.</summary>
        public static int MarriageProposalChance(GameState state,
            string suitorId, string fatherId)
        {
            if (state == null || state.Data == null) return 0;
            Officer suitor;
            if (!state.Data.OfficerById.TryGetValue(suitorId ?? "",
                    out suitor))
                return 0;
            int affinity = OfficerLife.Affinity(state, suitorId,
                fatherId);
            int chance = 30 +
                Math.Min(25, Math.Max(0,
                    affinity - AffinityMarriageThreshold) / 4) +
                (suitor.stats != null ? suitor.stats.charm / 10 : 0) +
                SpyStakeDuel.FamilyBondOf(state, fatherId) / 10;
            string suitorFaction;
            string fatherFaction;
            if (state.OfficerFaction.TryGetValue(suitorId,
                    out suitorFaction) &&
                state.OfficerFaction.TryGetValue(fatherId,
                    out fatherFaction) &&
                !string.IsNullOrEmpty(suitorFaction) &&
                suitorFaction == fatherFaction)
                chance += 10;
            return Math.Max(10, Math.Min(85, chance));
        }

        /// <summary>
        /// 친밀도 혼인 제안 실행. 확률로 성립하면 성인 딸을
        /// 정실/측실 혼인관계로 맞이하고(기존 규칙, 정실 교체
        /// 페널티 포함) 가문 관계·세력 관계·충성도가 오릅니다.
        /// 실패하면 친밀도가 떨어지고 쿨다운이 붙습니다.
        /// </summary>
        public static string TryProposeMarriage(GameState state,
            string suitorId, string fatherId, string rank, Random rng)
        {
            if (rng == null) rng = new Random();
            if (!CanProposeMarriage(state, suitorId, fatherId))
                return "";
            Officer suitor = state.Data.OfficerById[suitorId];
            Officer father = state.Data.OfficerById[fatherId];
            string daughterName = DaughterDisplayName(state, father);
            string suitorFaction;
            state.OfficerFaction.TryGetValue(suitorId,
                out suitorFaction);
            string fatherFaction;
            state.OfficerFaction.TryGetValue(fatherId,
                out fatherFaction);
            bool playerInvolved =
                suitorFaction == state.PlayerFactionId ||
                fatherFaction == state.PlayerFactionId;
            string msg;
            if (rng.Next(100) <
                MarriageProposalChance(state, suitorId, fatherId))
            {
                if (rank != "primary") rank = "secondary";
                string note = Marry(state, suitorId, fatherId,
                    fatherFaction ?? "", "daughter", rank, false);
                AdjustFamilyBond(state, fatherId, 20);
                if (!string.IsNullOrEmpty(suitorFaction) &&
                    !string.IsNullOrEmpty(fatherFaction) &&
                    suitorFaction != fatherFaction)
                    state.AddRelation(suitorFaction, fatherFaction, 10);
                state.AddLoyalty(suitorId, 3);
                OfficerLife.AddAffinity(state, suitorId, fatherId, 10);
                msg = L.F("affinity_marriage_accepted",
                    L.Name(suitor), L.Name(father), daughterName,
                    RankName(rank)) + note;
            }
            else
            {
                OfficerLife.AddAffinity(state, suitorId, fatherId, -25);
                state.MarriageProposalCooldownUntil[
                    ProposalKey(suitorId, fatherId)] =
                    state.TurnCount + MarriageProposalCooldownMonths;
                msg = L.F("affinity_marriage_rejected",
                    L.Name(father), L.Name(suitor),
                    MarriageProposalCooldownMonths);
            }
            state.AddLog(msg);
            if (playerInvolved) state.Alerts.Add(msg);
            return msg;
        }


        // ---------- 하녀 혼인 제안 / 인척 관계 ----------
        // 내 여자하인을 같은 세력 내 장수에게 혼인 제안할 수 있습니다.
        // 상대가 수락하면 하녀가 그 장수의 정실/측실 혼인관계가 되고,
        // 제안한 장수와 상대 장수 사이에 혈연/인척 관계가 생겨
        // 친밀도·충성도가 오르고 이반이 어려워집니다. 거절하면
        // 친밀도가 가볍게 떨어지고 쿨다운이 붙습니다. 성적 묘사 없이
        // 가문 관계 수치로만 처리합니다.

        public static List<InLawRelationRecord> InLawRelationsOf(
            GameState state, string officerId)
        {
            var result = new List<InLawRelationRecord>();
            if (state == null || string.IsNullOrEmpty(officerId))
                return result;
            foreach (InLawRelationRecord rel in
                     state.OfficerInLawRelations)
                if (rel != null &&
                    (rel.OfficerAId == officerId ||
                     rel.OfficerBId == officerId))
                    result.Add(rel);
            return result;
        }

        public static bool IsInLaw(GameState state, string a, string b)
        {
            if (state == null || string.IsNullOrEmpty(a) ||
                string.IsNullOrEmpty(b) || a == b)
                return false;
            foreach (InLawRelationRecord rel in
                     state.OfficerInLawRelations)
                if (rel != null &&
                    ((rel.OfficerAId == a && rel.OfficerBId == b) ||
                     (rel.OfficerAId == b && rel.OfficerBId == a)))
                    return true;
            return false;
        }

        /// <summary>같은 세력 안에 인척이 있는 장수인지(이반 억제 판정).</summary>
        public static bool HasInLawInFaction(GameState state,
            string officerId, string factionId)
        {
            if (state == null || string.IsNullOrEmpty(factionId))
                return false;
            foreach (InLawRelationRecord rel in
                     InLawRelationsOf(state, officerId))
            {
                string otherId = rel.OfficerAId == officerId
                    ? rel.OfficerBId : rel.OfficerAId;
                string otherFaction;
                if (state.OfficerFaction.TryGetValue(otherId ?? "",
                        out otherFaction) &&
                    otherFaction == factionId &&
                    !state.DeadOfficers.Contains(otherId))
                    return true;
            }
            return false;
        }

        private static string ServantProposalKey(string proposerId,
            string recipientId, HouseholdServantRecord servant)
        {
            return "servant|" + proposerId + "|" + recipientId + "|" +
                (servant != null ? servant.NameKo ?? "" : "");
        }

        public static int ServantProposalCooldownLeft(GameState state,
            string proposerId, string recipientId,
            HouseholdServantRecord servant)
        {
            int until;
            if (state == null || !state.MarriageProposalCooldownUntil
                    .TryGetValue(ServantProposalKey(proposerId,
                        recipientId, servant), out until))
                return 0;
            return Math.Max(0, until - state.TurnCount);
        }

        /// <summary>
        /// 하녀·측실 혼인 제안 후보: 같은 세력의 살아 있는 장수
        /// (본인·여성 장수·포로 제외). 군주가 능력 좋은 부하에게
        /// 혼인시키도록 종합 능력을 가장 크게 보고, 배우자 없음과
        /// 친밀도를 함께 반영해 앞에 둡니다.
        /// </summary>
        public static List<Officer> ServantMarriageCandidates(
            GameState state, string proposerId)
        {
            var result = new List<Officer>();
            if (state == null || state.Data == null) return result;
            string factionId;
            if (!state.OfficerFaction.TryGetValue(proposerId ?? "",
                    out factionId) || string.IsNullOrEmpty(factionId))
                return result;
            foreach (KeyValuePair<string, string> kv in
                     state.OfficerFaction)
            {
                if (kv.Value != factionId || kv.Key == proposerId ||
                    IsFemaleOfficer(kv.Key) ||
                    state.DeadOfficers.Contains(kv.Key) ||
                    state.PrisonerOf.ContainsKey(kv.Key))
                    continue;
                Officer o;
                if (state.Data.OfficerById.TryGetValue(kv.Key, out o))
                    result.Add(o);
            }
            result.Sort((a, b) =>
            {
                int scoreA = OfficerAbilityScore(a) +
                    (HasPrimary(state, a.id) ? 0 : 60) -
                    SpousesOf(state, a.id).Count * 15 +
                    OfficerLife.Affinity(state, proposerId, a.id);
                int scoreB = OfficerAbilityScore(b) +
                    (HasPrimary(state, b.id) ? 0 : 60) -
                    SpousesOf(state, b.id).Count * 15 +
                    OfficerLife.Affinity(state, proposerId, b.id);
                int byScore = scoreB.CompareTo(scoreA);
                if (byScore != 0) return byScore;
                return state.LoyaltyOf(a.id)
                    .CompareTo(state.LoyaltyOf(b.id));
            });
            return result;
        }

        public static bool CanProposeServantMarriage(GameState state,
            HouseholdServantRecord servant, string recipientId)
        {
            if (state == null || state.Data == null ||
                servant == null ||
                string.IsNullOrEmpty(servant.HolderOfficerId) ||
                string.IsNullOrEmpty(recipientId) ||
                servant.HolderOfficerId == recipientId ||
                IsFemaleOfficer(recipientId) ||
                !state.OfficerServants.Contains(servant) ||
                state.DeadOfficers.Contains(servant.HolderOfficerId) ||
                state.DeadOfficers.Contains(recipientId) ||
                state.PrisonerOf.ContainsKey(servant.HolderOfficerId) ||
                state.PrisonerOf.ContainsKey(recipientId))
                return false;
            string proposerFaction;
            string recipientFaction;
            if (!state.OfficerFaction.TryGetValue(
                    servant.HolderOfficerId, out proposerFaction) ||
                !state.OfficerFaction.TryGetValue(recipientId,
                    out recipientFaction) ||
                string.IsNullOrEmpty(proposerFaction) ||
                proposerFaction != recipientFaction)
                return false;
            return ServantProposalCooldownLeft(state,
                servant.HolderOfficerId, recipientId, servant) <= 0;
        }

        /// <summary>
        /// 하녀 혼인 제안 수락 확률(%). 하녀 매력·가사, 제안자 매력,
        /// 두 장수 친밀도가 높을수록 오르고, 상대에게 이미 정실이
        /// 있는데 정실로 제안하면 크게 내립니다.
        /// </summary>
        public static int ServantProposalChance(GameState state,
            HouseholdServantRecord servant, string recipientId,
            string rank)
        {
            if (state == null || servant == null ||
                state.Data == null)
                return 0;
            Officer proposer;
            state.Data.OfficerById.TryGetValue(
                servant.HolderOfficerId ?? "", out proposer);
            int affinity = OfficerLife.Affinity(state,
                servant.HolderOfficerId, recipientId);
            int chance = 30 + servant.Charm / 5 +
                servant.Housekeeping / 10 +
                Math.Min(25, affinity / 4) +
                (proposer != null && proposer.stats != null
                    ? proposer.stats.charm / 10 : 0);
            if (SpousesOf(state, recipientId).Count == 0)
                chance += 15;
            if (rank == "primary" &&
                HasPrimary(state, recipientId))
                chance -= 20;
            if (IsInLaw(state, servant.HolderOfficerId, recipientId))
                chance += 3;
            return Math.Max(5, Math.Min(90, chance));
        }

        /// <summary>
        /// 하녀 혼인 제안 실행. 수락하면 하녀가 상대 장수의 정실/측실
        /// 혼인관계가 되고 두 장수 사이에 인척 관계가 생깁니다
        /// (친밀도 +20, 상대 충성도 +4, 제안자 충성도 +2). 거절하면
        /// 친밀도가 가볍게 떨어지고 6개월 쿨다운이 붙습니다.
        /// </summary>
        public static string TryProposeServantMarriage(GameState state,
            HouseholdServantRecord servant, string recipientId,
            string rank, Random rng)
        {
            if (rng == null) rng = new Random();
            if (!CanProposeServantMarriage(state, servant,
                    recipientId))
                return "";
            if (rank != "primary") rank = "secondary";
            string proposerId = servant.HolderOfficerId;
            Officer proposer = state.Data.OfficerById[proposerId];
            Officer recipient = state.Data.OfficerById[recipientId];
            string womanName = ServantDisplayName(servant);
            string factionId;
            state.OfficerFaction.TryGetValue(proposerId,
                out factionId);
            string msg;
            if (rng.Next(100) < ServantProposalChance(state, servant,
                    recipientId, rank))
            {
                string note = ReplacePrimaryIfNeeded(state,
                    recipientId, rank);
                state.OfficerServants.Remove(servant);
                state.OfficerSpouses.Add(new SpouseRecord
                {
                    HolderOfficerId = recipientId,
                    OriginOfficerId = proposerId,
                    SpouseOfficerId = "",
                    SpouseNameKo = servant.NameKo ?? "",
                    SpouseNameEn = servant.NameEn ?? "",
                    OriginNameKo = servant.OriginNameKo ?? "",
                    OriginNameEn = servant.OriginNameEn ?? "",
                    OriginFactionId = factionId ?? "",
                    Kind = servant.Kind,
                    Rank = rank,
                    SinceTurn = state.TurnCount,
                    Children = 0,
                    FaceSeed = servant.FaceSeed,
                    Charm = servant.Charm,
                    Intelligence = servant.Intelligence,
                    Politics = servant.Politics,
                    Housekeeping = servant.Housekeeping,
                    ArrangedByOfficerId = proposerId,
                });
                bool alreadyInLaw = false;
                foreach (InLawRelationRecord rel in
                         state.OfficerInLawRelations)
                    if (rel != null &&
                        ((rel.OfficerAId == proposerId &&
                          rel.OfficerBId == recipientId) ||
                         (rel.OfficerAId == recipientId &&
                          rel.OfficerBId == proposerId)) &&
                        rel.WomanNameKo == (servant.NameKo ?? ""))
                        alreadyInLaw = true;
                if (!alreadyInLaw)
                    state.OfficerInLawRelations.Add(
                        new InLawRelationRecord
                        {
                            OfficerAId = proposerId,
                            OfficerBId = recipientId,
                            WomanNameKo = servant.NameKo ?? "",
                            WomanNameEn = servant.NameEn ?? "",
                            Rank = rank,
                            SinceTurn = state.TurnCount,
                        });
                OfficerLife.AddAffinity(state, proposerId,
                    recipientId, 20);
                state.AddLoyalty(recipientId, 4);
                state.AddLoyalty(proposerId, 2);
                msg = L.F("servant_marriage_accepted",
                    L.Name(proposer), womanName, L.Name(recipient),
                    RankName(rank)) + note;
            }
            else
            {
                OfficerLife.AddAffinity(state, proposerId,
                    recipientId, -5);
                state.MarriageProposalCooldownUntil[
                    ServantProposalKey(proposerId, recipientId,
                        servant)] =
                    state.TurnCount + MarriageProposalCooldownMonths;
                msg = L.F("servant_marriage_rejected",
                    L.Name(recipient), L.Name(proposer), womanName,
                    MarriageProposalCooldownMonths);
            }
            state.AddLog(msg);
            if (factionId == state.PlayerFactionId)
                state.Alerts.Add(msg);
            return msg;
        }


        // ---------- 측실 혼인 제안 ----------
        // 내 측실(첩)도 하녀와 같은 방식으로 같은 세력 장수에게
        // 혼인 제안할 수 있습니다. 정실은 한 명 원칙을 지키기 위해
        // 제안 대상에서 제외합니다. 성립하면 측실 기록이 상대
        // 장수의 정실/측실 배우자로 옮겨가고, 원래 장수와의 자녀
        // 기록(Children)은 그대로 유지되며 인척 관계가 생깁니다.

        private static string ConcubineProposalKey(string proposerId,
            string recipientId, SpouseRecord spouse)
        {
            return "concubine|" + proposerId + "|" + recipientId +
                "|" + (spouse != null
                    ? (spouse.SpouseOfficerId ?? "") + "|" +
                      (spouse.SpouseNameKo ?? "") + "|" +
                      spouse.SinceTurn
                    : "");
        }

        public static int ConcubineProposalCooldownLeft(
            GameState state, string proposerId, string recipientId,
            SpouseRecord spouse)
        {
            int until;
            if (state == null || !state.MarriageProposalCooldownUntil
                    .TryGetValue(ConcubineProposalKey(proposerId,
                        recipientId, spouse), out until))
                return 0;
            return Math.Max(0, until - state.TurnCount);
        }

        /// <summary>제안 대상이 되는 내 측실 목록(정실 제외).</summary>
        public static List<SpouseRecord> ProposableConcubinesOf(
            GameState state, string holderOfficerId)
        {
            var result = new List<SpouseRecord>();
            foreach (SpouseRecord r in SpousesOf(state,
                         holderOfficerId))
                if (r.Rank != "primary" && r.HeirDueTurn < 0)
                    result.Add(r);
            return result;
        }

        /// <summary>
        /// 측실의 유효 매력. 일반 여성은 랜덤 능력치, 유명 여성
        /// 장수는 장수 데이터의 매력을 씁니다(없으면 기본 50).
        /// </summary>
        public static int ConcubineCharm(GameState state,
            SpouseRecord spouse)
        {
            return EffectiveSpouseCharm(state, spouse);
        }

        /// <summary>측실의 유효 가사(없으면 정치, 그것도 없으면 50).</summary>
        public static int ConcubineHousekeeping(GameState state,
            SpouseRecord spouse)
        {
            return EffectiveSpouseHousekeeping(state, spouse);
        }

        public static bool CanProposeConcubineMarriage(
            GameState state, SpouseRecord spouse, string recipientId)
        {
            if (state == null || state.Data == null ||
                spouse == null || spouse.Rank == "primary" ||
                spouse.HeirDueTurn >= 0 ||
                string.IsNullOrEmpty(spouse.HolderOfficerId) ||
                string.IsNullOrEmpty(recipientId) ||
                spouse.HolderOfficerId == recipientId ||
                spouse.SpouseOfficerId == recipientId ||
                IsFemaleOfficer(recipientId) ||
                !state.OfficerSpouses.Contains(spouse) ||
                state.DeadOfficers.Contains(spouse.HolderOfficerId) ||
                state.DeadOfficers.Contains(recipientId) ||
                state.PrisonerOf.ContainsKey(spouse.HolderOfficerId) ||
                state.PrisonerOf.ContainsKey(recipientId))
                return false;
            string proposerFaction;
            string recipientFaction;
            if (!state.OfficerFaction.TryGetValue(
                    spouse.HolderOfficerId, out proposerFaction) ||
                !state.OfficerFaction.TryGetValue(recipientId,
                    out recipientFaction) ||
                string.IsNullOrEmpty(proposerFaction) ||
                proposerFaction != recipientFaction)
                return false;
            return ConcubineProposalCooldownLeft(state,
                spouse.HolderOfficerId, recipientId, spouse) <= 0;
        }

        /// <summary>
        /// 측실 혼인 제안 수락 확률(%). 하녀 제안과 같은 구조에
        /// 측실 매력·가사를 반영하고, 자녀가 있으면 혈연이 더
        /// 단단해져 소폭 오릅니다.
        /// </summary>
        public static int ConcubineProposalChance(GameState state,
            SpouseRecord spouse, string recipientId, string rank)
        {
            if (state == null || spouse == null ||
                state.Data == null)
                return 0;
            Officer proposer;
            state.Data.OfficerById.TryGetValue(
                spouse.HolderOfficerId ?? "", out proposer);
            int affinity = OfficerLife.Affinity(state,
                spouse.HolderOfficerId, recipientId);
            int chance = 30 + ConcubineCharm(state, spouse) / 5 +
                ConcubineHousekeeping(state, spouse) / 10 +
                Math.Min(25, affinity / 4) +
                Math.Min(10, Math.Max(0, spouse.Children) * 5) +
                (proposer != null && proposer.stats != null
                    ? proposer.stats.charm / 10 : 0);
            if (SpousesOf(state, recipientId).Count == 0)
                chance += 15;
            if (rank == "primary" &&
                HasPrimary(state, recipientId))
                chance -= 20;
            if (IsInLaw(state, spouse.HolderOfficerId, recipientId))
                chance += 3;
            return Math.Max(5, Math.Min(90, chance));
        }

        /// <summary>
        /// 측실 혼인 제안 실행. 수락하면 측실 기록이 상대 장수의
        /// 정실/측실 배우자로 옮겨가고(자녀 기록 유지) 두 장수
        /// 사이에 인척 관계가 생깁니다. 거절하면 친밀도가 가볍게
        /// 떨어지고 6개월 쿨다운이 붙습니다.
        /// </summary>
        public static string TryProposeConcubineMarriage(
            GameState state, SpouseRecord spouse,
            string recipientId, string rank, Random rng)
        {
            if (rng == null) rng = new Random();
            if (!CanProposeConcubineMarriage(state, spouse,
                    recipientId))
                return "";
            if (rank != "primary") rank = "secondary";
            string proposerId = spouse.HolderOfficerId;
            Officer proposer = state.Data.OfficerById[proposerId];
            Officer recipient = state.Data.OfficerById[recipientId];
            string womanName = SpouseDisplayName(state, spouse);
            if (string.IsNullOrEmpty(womanName))
                womanName = RankName("secondary");
            string factionId;
            state.OfficerFaction.TryGetValue(proposerId,
                out factionId);
            string msg;
            if (rng.Next(100) < ConcubineProposalChance(state,
                    spouse, recipientId, rank))
            {
                string note = ReplacePrimaryIfNeeded(state,
                    recipientId, rank);
                // 기록 자체를 옮겨 자녀 수·얼굴·능력치를 유지합니다.
                spouse.HolderOfficerId = recipientId;
                spouse.Rank = rank;
                spouse.ArrangedByOfficerId = proposerId;
                string nameKo = spouse.SpouseNameKo ?? "";
                string nameEn = spouse.SpouseNameEn ?? "";
                Officer spouseOfficer;
                if (string.IsNullOrEmpty(nameKo) &&
                    !string.IsNullOrEmpty(spouse.SpouseOfficerId) &&
                    state.Data.OfficerById.TryGetValue(
                        spouse.SpouseOfficerId, out spouseOfficer))
                {
                    nameKo = spouseOfficer.name_ko ?? "";
                    nameEn = spouseOfficer.name_en ?? "";
                }
                bool alreadyInLaw = false;
                foreach (InLawRelationRecord rel in
                         state.OfficerInLawRelations)
                    if (rel != null &&
                        ((rel.OfficerAId == proposerId &&
                          rel.OfficerBId == recipientId) ||
                         (rel.OfficerAId == recipientId &&
                          rel.OfficerBId == proposerId)) &&
                        rel.WomanNameKo == nameKo)
                        alreadyInLaw = true;
                if (!alreadyInLaw)
                    state.OfficerInLawRelations.Add(
                        new InLawRelationRecord
                        {
                            OfficerAId = proposerId,
                            OfficerBId = recipientId,
                            WomanNameKo = nameKo,
                            WomanNameEn = nameEn,
                            Rank = rank,
                            SinceTurn = state.TurnCount,
                        });
                OfficerLife.AddAffinity(state, proposerId,
                    recipientId, 20);
                state.AddLoyalty(recipientId, 4);
                state.AddLoyalty(proposerId, 2);
                msg = L.F("concubine_marriage_accepted",
                    L.Name(proposer), womanName, L.Name(recipient),
                    RankName(rank)) + note;
            }
            else
            {
                OfficerLife.AddAffinity(state, proposerId,
                    recipientId, -5);
                state.MarriageProposalCooldownUntil[
                    ConcubineProposalKey(proposerId, recipientId,
                        spouse)] =
                    state.TurnCount + MarriageProposalCooldownMonths;
                msg = L.F("concubine_marriage_rejected",
                    L.Name(recipient), L.Name(proposer), womanName,
                    MarriageProposalCooldownMonths);
            }
            state.AddLog(msg);
            if (factionId == state.PlayerFactionId)
                state.Alerts.Add(msg);
            return msg;
        }


        // ---------- 군주 이혼 강요 ----------
        // 플레이어가 군주일 때 같은 세력 장수의 부인(정실/측실)을
        // 이혼 강요해 군주의 측실로 삼을 수 있습니다. 대가로 해당
        // 장수는 모멸감으로 충성도가 급락하고 높은 확률로 적대
        // 세력으로 이반/망명하며, 가문 관계와 세력 평판(타 세력
        // 관계)이 떨어지고 다른 장수 충성도도 소폭 하락합니다.
        // 성적 묘사 없이 혼인관계 수치로만 반영합니다.

        public static bool CanCommand(GameState s,string id)
        {
            if(s?.Data==null || string.IsNullOrEmpty(id))return false;
            var ruler=s.RulerOf(s.PlayerFactionId);
            return ruler!=null && (!s.IsOfficerMode || s.PlayerOfficerId==ruler.id) &&
                id!=ruler.id && s.Data.OfficerById.ContainsKey(id) &&
                s.OfficerFaction.TryGetValue(id,out var faction) && faction==s.PlayerFactionId &&
                !s.DeadOfficers.Contains(ruler.id) && !s.DeadOfficers.Contains(id) &&
                !s.PrisonerOf.ContainsKey(ruler.id) && !s.PrisonerOf.ContainsKey(id);
        }

        static void ResentCommand(GameState s,string id,string ruler)
        {
            OfficerLife.AddAffinity(s,ruler,id,-OfficerLife.Affinity(s,ruler,id));
            s.AddPairGrudge(id,ruler,35);
            s.OfficerGrudgeFaction[id]=s.PlayerFactionId;
            s.OfficerGrudge.TryGetValue(id,out int prior);
            s.OfficerGrudge[id]=Math.Max(60,prior);
        }

        public static bool Confiscate(GameState s,string id,string item)
        {
            if(!CanCommand(s,id) || item=="chuanguo_yuxi")return false;
            var ruler=s.RulerOf(s.PlayerFactionId);
            if(!OfficerLife.TransferItem(s,id,ruler.id,item))return false;
            ResentCommand(s,id,ruler.id);
            s.AddLog(L.Name(ruler)+" · "+L.Name(s.Data.OfficerById[id])+"의 "+OfficerLife.ItemById(item).Name+" 몰수 · 원한");
            return true;
        }

        static bool EligibleRelative(GameState s,string id)
        {
            if(string.IsNullOrEmpty(id))return true;
            return id!=s.RulerOf(s.PlayerFactionId).id && !s.DeadOfficers.Contains(id) &&
                (!s.Data.OfficerById.TryGetValue(id,out var person) || s.AgeOf(person)>=18);
        }

        public static bool CanForceDivorce(GameState state, SpouseRecord spouse)
        {
            return spouse!=null && CanCommand(state,spouse.HolderOfficerId) &&
                state.OfficerSpouses.Contains(spouse) && spouse.HeirDueTurn<0 &&
                EligibleRelative(state,spouse.SpouseOfficerId);
        }

        public static SpouseRecord CommandDaughter(GameState s,string id)
        {
            if(!CanCommand(s,id))return null;
            var father=s.Data.OfficerById[id];
            if(!HasAdultDaughter(s,father))return null;
            var child=AdultDaughterChild(s,id);
            if(child!=null && s.TurnCount-child.BirthTurn<216)return null;
            if(child==null && s.OfficerChildren.Exists(c=>c!=null && c.FatherOfficerId==id && c.Gender=="female"))return null;
            string person=child!=null?child.OfficerId:FamousSpouseFor(id,"daughter")?.SpouseOfficerId;
            if(!EligibleRelative(s,person))return null;
            foreach(var servant in s.OfficerServants)
                if(servant!=null && ((servant.OriginId==id && servant.Kind=="daughter") ||
                    (!string.IsNullOrEmpty(person) && servant.OfficerId==person)))return null;
            foreach(var sp in s.OfficerSpouses)
                if(sp!=null && !string.IsNullOrEmpty(person) && sp.SpouseOfficerId==person)return null;
            return new SpouseRecord{HolderOfficerId=id,OriginOfficerId=id,OriginFactionId=s.PlayerFactionId,
                Kind="daughter",Rank="secondary",SpouseOfficerId=person??"",SinceTurn=s.TurnCount,
                SpouseNameKo=child?.NameKo??DaughterDisplayName(s,father),SpouseNameEn=child?.NameEn??""};
        }

        /// <summary>이혼 강요 시 해당 장수가 이반할 확률(%).</summary>
        public static int ForceDivorceDefectChance(GameState state,
            SpouseRecord spouse)
        {
            if (state == null || spouse == null) return 0;
            int chance = 65 +
                (spouse.Rank == "primary" ? 15 : 0) -
                state.LoyaltyOf(spouse.HolderOfficerId) / 5;
            return Math.Max(40, Math.Min(90, chance));
        }

        private static string HostileFactionFor(GameState state)
        {
            string best = null;
            int bestRelation = int.MaxValue;
            foreach (KeyValuePair<string, FactionState> kv in
                     state.Factions)
            {
                if (kv.Key == state.PlayerFactionId ||
                    kv.Key == "Neutral" || kv.Value == null ||
                    !kv.Value.Alive ||
                    state.CitiesOf(kv.Key).Count == 0)
                    continue;
                int relation = state.GetRelation(
                    state.PlayerFactionId, kv.Key);
                if (state.AreAllied(state.PlayerFactionId, kv.Key))
                    relation += 100;
                if (relation < bestRelation)
                {
                    bestRelation = relation;
                    best = kv.Key;
                }
            }
            return best;
        }

        public static string TryForceDivorce(GameState state,SpouseRecord spouse,Random rng)
            => CommandFamily(state,spouse,"secondary",false,rng);

        public static string CommandFamily(GameState state,SpouseRecord spouse,string role,bool daughter,Random rng)
        {
            if(spouse==null || (role!="primary" && role!="secondary" && role!="servant"))return "";
            if(daughter)
            {
                var current=CommandDaughter(state,spouse.HolderOfficerId);
                if(current==null || current.SpouseOfficerId!=spouse.SpouseOfficerId ||
                    current.SpouseNameKo!=spouse.SpouseNameKo)return "";
                spouse=current;
            }
            else if(!CanForceDivorce(state,spouse))return "";
            if(rng==null)rng=new Random();
            Officer ruler = state.RulerOf(state.PlayerFactionId);
            string victimId = spouse.HolderOfficerId;
            Officer victim = state.Data.OfficerById[victimId];
            string womanName = SpouseDisplayName(state, spouse);
            if (string.IsNullOrEmpty(womanName))
                womanName = RankName(spouse.Rank);
            string oldRank = spouse.Rank;
            int defectChance = ForceDivorceDefectChance(state,
                spouse);

            if(role=="servant" && !OfficerLife.HasRoom(state,ruler.id))return "";
            if(role=="primary")ReplacePrimaryIfNeeded(state,ruler.id,role);
            if(daughter)state.OfficerSpouses.Add(spouse);
            spouse.HolderOfficerId=ruler.id;
            spouse.Rank=role=="primary"?"primary":"secondary";
            spouse.ArrangedByOfficerId=ruler.id;
            if(role=="servant")ChooseHouseholdRole(state,ruler.id,null,spouse,role,rng);

            // 모멸감: 충성도 급락, 가문 관계·친밀도 하락, 원한 기록
            state.AddLoyalty(victimId, -45);
            state.OfficerFamilyBond[victimId] =
                Math.Max(-100, Math.Min(100,
                    SpyStakeDuel.FamilyBondOf(state, victimId) - 40));
            ResentCommand(state,victimId,ruler.id);

            // 세력 내 평판: 다른 장수 충성도 소폭 하락, 타 세력
            // 관계 하락
            foreach (KeyValuePair<string, string> kv in
                     new List<KeyValuePair<string, string>>(
                         state.OfficerFaction))
                if (kv.Value == state.PlayerFactionId &&
                    kv.Key != ruler.id && kv.Key != victimId &&
                    !state.DeadOfficers.Contains(kv.Key))
                    state.AddLoyalty(kv.Key, -3);
            foreach (KeyValuePair<string, FactionState> kv in
                     state.Factions)
                if (kv.Key != state.PlayerFactionId &&
                    kv.Key != "Neutral" && kv.Value != null &&
                    kv.Value.Alive)
                    state.AddRelation(state.PlayerFactionId, kv.Key,
                        -5);

            string msg=L.Name(victim)+"의 "+(daughter?"성인 딸":RankName(oldRank))+" "+womanName+
                " → "+L.Name(ruler)+"의 "+(role=="servant"?"하인":RankName(role))+" · 친밀도 0 · 원한";
            if (rng.Next(100) < defectChance)
            {
                FactionState pf = state.PlayerFaction;
                if (pf != null)
                {
                    if (pf.StrategistOfficerId == victimId)
                        pf.StrategistOfficerId = "";
                    pf.AdvisorOfficerIds.Remove(victimId);
                }
                string hostile = HostileFactionFor(state);
                if (!string.IsNullOrEmpty(hostile))
                {
                    state.JoinFaction(victimId, hostile, 55);
                    msg += " " + L.F("forced_divorce_defected",
                        L.Name(victim),
                        state.FactionName(hostile));
                }
                else
                {
                    state.OfficerFaction.Remove(victimId);
                    state.OfficerCity.Remove(victimId);
                    state.OfficerLoyalty.Remove(victimId);
                    msg += " " + L.F("forced_divorce_left",
                        L.Name(victim));
                }
            }
            else
            {
                msg += " " + L.F("forced_divorce_stayed",
                    L.Name(victim), state.LoyaltyOf(victimId));
            }
            state.AddLog(msg);
            state.Alerts.Add(msg);
            return msg;
        }

        // ---------- 왕의 혼인 조정 권한 / 혼인동맹 ----------

        public static bool IsMarriedFemaleOfficer(GameState state,
            string officerId)
        {
            foreach (SpouseRecord sp in state.OfficerSpouses)
                if (sp != null && sp.SpouseOfficerId == officerId)
                    return true;
            return false;
        }

        /// <summary>세력 내 미혼 여성 장수 목록.</summary>
        public static List<Officer> UnmarriedFemaleOfficers(
            GameState state, string factionId)
        {
            var result = new List<Officer>();
            foreach (KeyValuePair<string, string> kv in
                     state.OfficerFaction)
            {
                if (kv.Value != factionId ||
                    !IsFemaleOfficer(kv.Key) ||
                    state.DeadOfficers.Contains(kv.Key) ||
                    IsMarriedFemaleOfficer(state, kv.Key))
                    continue;
                Officer o;
                if (state.Data.OfficerById.TryGetValue(kv.Key, out o))
                    result.Add(o);
            }
            return result;
        }

        private static SpouseRecord AddOfficerSpouseRecord(
            GameState state, string holderId, string femaleOfficerId,
            string originFactionId, string rank, string arrangedBy)
        {
            if (rank != "primary") rank = "secondary";
            ReplacePrimaryIfNeeded(state, holderId, rank);
            var record = new SpouseRecord
            {
                HolderOfficerId = holderId,
                OriginOfficerId = femaleOfficerId,
                SpouseOfficerId = femaleOfficerId,
                OriginFactionId = originFactionId ?? "",
                Kind = "daughter",
                Rank = rank,
                SinceTurn = state.TurnCount,
                ArrangedByOfficerId = arrangedBy ?? "",
            };
            record.Charm = EffectiveSpouseCharm(state, record);
            record.Intelligence =
                EffectiveSpouseIntelligence(state, record);
            record.Politics = EffectiveSpousePolitics(state, record);
            record.Housekeeping =
                EffectiveSpouseHousekeeping(state, record);
            state.OfficerSpouses.Add(record);
            return record;
        }

        /// <summary>
        /// 칭왕 이후 군주 권한: 세력 내 미혼 여성 장수를 왕의
        /// 측실로 들이거나 다른 장수와 혼인시킵니다. 반발로
        /// 여성 장수·상대 장수 충성도와 친밀도가 변동합니다.
        /// 성적 묘사 없이 혼인관계 수치로만 반영합니다.
        /// </summary>
        public static string KingArrangeMarriage(GameState state,
            string femaleOfficerId, string targetOfficerId,
            string rank, Random rng)
        {
            if (rng == null) rng = new Random();
            FactionState pf = state.PlayerFaction;
            Officer ruler = state.RulerOf(state.PlayerFactionId);
            if (pf == null || pf.TitleRank < 1 || ruler == null)
                return "";
            string femaleFaction, targetFaction;
            if (!state.OfficerFaction.TryGetValue(femaleOfficerId,
                    out femaleFaction) ||
                femaleFaction != state.PlayerFactionId ||
                !IsFemaleOfficer(femaleOfficerId) ||
                IsMarriedFemaleOfficer(state, femaleOfficerId) ||
                !state.OfficerFaction.TryGetValue(targetOfficerId,
                    out targetFaction) ||
                targetFaction != state.PlayerFactionId ||
                femaleOfficerId == targetOfficerId)
                return "";
            Officer female = state.Data.OfficerById[femaleOfficerId];
            Officer target = state.Data.OfficerById[targetOfficerId];
            bool toKing = targetOfficerId == ruler.id;
            AddOfficerSpouseRecord(state, targetOfficerId,
                femaleOfficerId, state.PlayerFactionId,
                toKing ? "secondary" : rank, ruler.id);
            // 반발/호의: 왕의 측실이면 원한이, 장수와의 혼인이면
            // 대체로 호의가 생깁니다.
            if (toKing)
            {
                state.AddLoyalty(femaleOfficerId, -12);
                OfficerLife.AddAffinity(state, ruler.id,
                    femaleOfficerId, -20);
                state.OfficerGrudgeFaction[femaleOfficerId] =
                    state.PlayerFactionId;
                state.OfficerGrudge[femaleOfficerId] = 25;
            }
            else
            {
                state.AddLoyalty(femaleOfficerId, 4);
                state.AddLoyalty(targetOfficerId, 6);
                OfficerLife.AddAffinity(state, femaleOfficerId,
                    targetOfficerId, 25);
            }
            string msg = L.F(toKing
                    ? "king_concubine_done" : "king_marriage_done",
                L.Name(ruler), L.Name(female), L.Name(target));
            state.AddLog(msg);
            state.Alerts.Add(msg);
            return msg;
        }

        /// <summary>
        /// 칭왕 이후 군주 권한: 세력 내 기존 혼인을 이혼시킵니다.
        /// 양쪽 충성도 하락과 원한이 남습니다.
        /// </summary>
        public static string KingDivorce(GameState state,
            SpouseRecord spouse, Random rng)
        {
            if (rng == null) rng = new Random();
            FactionState pf = state.PlayerFaction;
            Officer ruler = state.RulerOf(state.PlayerFactionId);
            if (pf == null || pf.TitleRank < 1 || ruler == null ||
                spouse == null ||
                !state.OfficerSpouses.Contains(spouse))
                return "";
            string holderFaction;
            if (!state.OfficerFaction.TryGetValue(
                    spouse.HolderOfficerId, out holderFaction) ||
                holderFaction != state.PlayerFactionId)
                return "";
            string womanName = SpouseDisplayName(state, spouse);
            Officer holder;
            state.Data.OfficerById.TryGetValue(
                spouse.HolderOfficerId, out holder);
            state.OfficerSpouses.Remove(spouse);
            state.AddLoyalty(spouse.HolderOfficerId, -20);
            OfficerLife.AddAffinity(state, ruler.id,
                spouse.HolderOfficerId, -30);
            state.OfficerGrudgeFaction[spouse.HolderOfficerId] =
                state.PlayerFactionId;
            state.OfficerGrudge[spouse.HolderOfficerId] = 35;
            if (!string.IsNullOrEmpty(spouse.SpouseOfficerId))
            {
                state.AddLoyalty(spouse.SpouseOfficerId, -10);
                state.OfficerGrudgeFaction[spouse.SpouseOfficerId] =
                    state.PlayerFactionId;
                state.OfficerGrudge[spouse.SpouseOfficerId] = 20;
            }
            string msg = L.F("king_divorce_done", L.Name(ruler),
                holder != null ? L.Name(holder) : "",
                womanName);
            state.AddLog(msg);
            state.Alerts.Add(msg);
            return msg;
        }

        /// <summary>
        /// 혼인동맹 제안: 아군 미혼 여성 장수를 상대 군주와
        /// 혼인시켜 동맹을 맺습니다. 성공 시 동맹+관계 대폭 상승,
        /// 파기 시 반발이 일반 동맹보다 큽니다.
        /// </summary>
        public static string ProposeMarriageAlliance(GameState state,
            string fromId, string toId, Random rng)
        {
            if (rng == null) rng = new Random();
            FactionState from, to;
            if (!state.Factions.TryGetValue(fromId, out from) ||
                !state.Factions.TryGetValue(toId, out to) ||
                !to.Alive || state.AreAllied(fromId, toId) ||
                DiplomacyAdvisor.AtWar(state, fromId, toId))
                return null;
            List<Officer> women =
                UnmarriedFemaleOfficers(state, fromId);
            Officer targetRuler = state.RulerOf(toId);
            if (women.Count == 0 || targetRuler == null) return null;
            Officer bride = women[0];
            int relation = state.GetRelation(fromId, toId);
            int chance = Math.Max(5, Math.Min(95,
                35 + relation / 2 +
                state.EffectiveStat(bride, "charm") / 5 +
                from.TitleRank * 8 - to.TitleRank * 5 +
                Math.Max(-30, from.DiplomaticTrust / 2)));
            if (rng.Next(100) >= chance)
            {
                state.AddRelation(fromId, toId, -5);
                string rejected = L.F(
                    "log_marriage_alliance_rejected",
                    state.FactionName(toId), L.Name(bride), chance);
                state.AddLog(rejected);
                return rejected;
            }
            AddOfficerSpouseRecord(state, targetRuler.id, bride.id,
                fromId, "secondary",
                state.RulerOf(fromId) != null
                    ? state.RulerOf(fromId).id : "");
            // 여성 장수는 상대 세력으로 옮겨갑니다.
            string targetCity;
            if (!state.OfficerCity.TryGetValue(targetRuler.id,
                    out targetCity) ||
                string.IsNullOrEmpty(targetCity))
            {
                var cities = state.CitiesOf(toId);
                targetCity = cities.Count > 0 ? cities[0].Id : "";
            }
            state.ResetMeritForFaction(bride.id, toId);
            state.OfficerFaction[bride.id] = toId;
            if (!string.IsNullOrEmpty(targetCity))
                state.OfficerCity[bride.id] = targetCity;
            state.OfficerLoyalty[bride.id] = 70;
            string key = GameState.PairKey(fromId, toId);
            state.RegisterAlliance(fromId, toId, true);
            state.WarUntilTurn.Remove(key);
            state.AddRelation(fromId, toId, 30);
            string msg = L.F("log_marriage_alliance",
                state.FactionName(fromId), L.Name(bride),
                state.FactionName(toId), L.Name(targetRuler), chance);
            state.AddLog(msg);
            state.Alerts.Add(msg);
            return msg;
        }

        /// <summary>
        /// 외교 조건 혼인 성립: 아군 미혼 여성 장수를 상대 군주의
        /// 첩(측실)/딸(정실)로 보내고 혼인동맹으로 기록합니다.
        /// </summary>
        public static bool ApplyOfferMarriage(GameState state,
            string fromId, string toId, string rank)
        {
            if (state == null) return false;
            var women = UnmarriedFemaleOfficers(state, fromId);
            Officer targetRuler = state.RulerOf(toId);
            if (women.Count == 0 || targetRuler == null) return false;
            Officer bride = women[0];
            AddOfficerSpouseRecord(state, targetRuler.id, bride.id,
                fromId, rank,
                state.RulerOf(fromId) != null
                    ? state.RulerOf(fromId).id : "");
            string targetCity;
            if (!state.OfficerCity.TryGetValue(targetRuler.id,
                    out targetCity) ||
                string.IsNullOrEmpty(targetCity))
            {
                var cities = state.CitiesOf(toId);
                targetCity = cities.Count > 0 ? cities[0].Id : "";
            }
            state.ResetMeritForFaction(bride.id, toId);
            state.OfficerFaction[bride.id] = toId;
            if (!string.IsNullOrEmpty(targetCity))
                state.OfficerCity[bride.id] = targetCity;
            state.OfficerLoyalty[bride.id] = 70;
            string key = GameState.PairKey(fromId, toId);
            state.RegisterAlliance(fromId, toId, true);
            state.AddRelation(fromId, toId, rank == "primary" ? 25 : 15);
            return true;
        }

        /// <summary>
        /// 계략 이혼: 손부인 사례처럼 거짓 정보(어머니가 오늘내일
        /// 한다는 등)를 흘려 혼인을 파탄 냅니다. 지력 기반 성공/
        /// 발각 확률. 성공하면 혼인동맹이 파탄 나지만, 발각되지
        /// 않으면 동맹 파기 적대감이 줄고 발각되면 크게 늘어납니다.
        /// </summary>
        /// <summary>계략 이혼 성공 확률(%). 실행 판정과 동일식.</summary>
        public static int PlotDivorceChance(GameState state,
            string plotterFactionId, SpouseRecord spouse)
        {
            if (state == null || spouse == null) return 0;
            int bestInt = 0;
            foreach (KeyValuePair<string, string> kv in
                     state.OfficerFaction)
            {
                if (kv.Value != plotterFactionId) continue;
                Officer o;
                if (!state.Data.OfficerById.TryGetValue(kv.Key, out o))
                    continue;
                bestInt = Math.Max(bestInt,
                    state.EffectiveIntelligence(o));
            }
            Officer holder;
            state.Data.OfficerById.TryGetValue(
                spouse.HolderOfficerId, out holder);
            int holderInt = holder != null
                ? state.EffectiveIntelligence(holder) : 50;
            int wifeInt = EffectiveSpouseIntelligence(state, spouse);
            return Math.Max(5, Math.Min(90,
                40 + (bestInt - (holderInt + wifeInt) / 2)));
        }

        /// <summary>계략 이혼 발각 확률(%). 실행 판정과 동일식.</summary>
        public static int PlotDivorceDetectChance(GameState state,
            string plotterFactionId, SpouseRecord spouse)
        {
            if (state == null || spouse == null) return 0;
            int bestInt = 0;
            foreach (KeyValuePair<string, string> kv in
                     state.OfficerFaction)
            {
                if (kv.Value != plotterFactionId) continue;
                Officer o;
                if (!state.Data.OfficerById.TryGetValue(kv.Key, out o))
                    continue;
                bestInt = Math.Max(bestInt,
                    state.EffectiveIntelligence(o));
            }
            Officer holder;
            state.Data.OfficerById.TryGetValue(
                spouse.HolderOfficerId, out holder);
            int holderInt = holder != null
                ? state.EffectiveIntelligence(holder) : 50;
            return Math.Max(5, Math.Min(85,
                45 - (bestInt - holderInt) / 2));
        }

        public static string PlotDivorce(GameState state,
            string plotterFactionId, SpouseRecord spouse, Random rng)
        {
            if (rng == null) rng = new Random();
            if (state == null || spouse == null ||
                !state.OfficerSpouses.Contains(spouse))
                return "";
            Officer executor = null;
            int bestInt = 0;
            foreach (KeyValuePair<string, string> kv in
                     state.OfficerFaction)
            {
                if (kv.Value != plotterFactionId) continue;
                Officer o;
                if (!state.Data.OfficerById.TryGetValue(kv.Key, out o))
                    continue;
                int intel = state.EffectiveIntelligence(o);
                if (intel > bestInt) { bestInt = intel; executor = o; }
            }
            if (executor == null) return "";
            Officer holder;
            state.Data.OfficerById.TryGetValue(
                spouse.HolderOfficerId, out holder);
            int holderInt = holder != null
                ? state.EffectiveIntelligence(holder) : 50;
            int wifeInt = EffectiveSpouseIntelligence(state, spouse);
            int successChance = Math.Max(5, Math.Min(90,
                40 + (bestInt - (holderInt + wifeInt) / 2)));
            int detectChance = Math.Max(5, Math.Min(85,
                45 - (bestInt - holderInt) / 2));
            string womanName = SpouseDisplayName(state, spouse);
            string holderFaction;
            state.OfficerFaction.TryGetValue(spouse.HolderOfficerId,
                out holderFaction);
            string originFaction = spouse.OriginFactionId;
            bool detected = rng.Next(100) < detectChance;
            bool success = state.ConsumeOutcome(
                GameState.PlotOutcomeKey(state.TurnCount,
                    spouse.HolderOfficerId,
                    spouse.SpouseOfficerId ?? womanName),
                successChance, rng);
            if (!success)
            {
                string fail = L.F(detected
                        ? "plot_divorce_detected_fail"
                        : "plot_divorce_fail",
                    L.Name(executor), womanName, successChance);
                if (detected && !string.IsNullOrEmpty(holderFaction))
                {
                    state.AddRelation(plotterFactionId,
                        holderFaction, -25);
                    FactionState pf;
                    if (state.Factions.TryGetValue(plotterFactionId,
                            out pf))
                        pf.DiplomaticTrust = Math.Max(-100,
                            pf.DiplomaticTrust - 20);
                    Officer plotRuler =
                        state.RulerOf(plotterFactionId);
                    if (plotRuler != null)
                        state.RecordBetrayal(plotRuler.id, 12,
                            "trust_reason_plot");
                }
                state.AddLog(fail);
                state.Alerts.Add(fail);
                return fail;
            }
            state.OfficerSpouses.Remove(spouse);
            // 여성 장수는 원래 세력으로 돌아갑니다.
            if (!string.IsNullOrEmpty(spouse.SpouseOfficerId) &&
                !string.IsNullOrEmpty(originFaction) &&
                state.Factions.ContainsKey(originFaction))
            {
                state.ResetMeritForFaction(
                    spouse.SpouseOfficerId, originFaction);
                state.OfficerFaction[spouse.SpouseOfficerId] =
                    originFaction;
                var cities = state.CitiesOf(originFaction);
                if (cities.Count > 0)
                    state.OfficerCity[spouse.SpouseOfficerId] =
                        cities[0].Id;
            }
            // 혼인동맹 파탄 처리
            bool marriageAllianceBroken = false;
            if (!string.IsNullOrEmpty(holderFaction) &&
                !string.IsNullOrEmpty(originFaction) &&
                holderFaction != originFaction)
            {
                string key = GameState.PairKey(holderFaction,
                    originFaction);
                if (state.MarriageAlliances.Remove(key))
                {
                    marriageAllianceBroken = true;
                    state.Alliances.Remove(key);
                    state.ClearAlliancePeriod(key);
                    if (detected)
                    {
                        // 발각: 계략자 세력에 전 세력 적대감
                        state.AddRelation(holderFaction,
                            originFaction, -40);
                        FactionState pf;
                        if (state.Factions.TryGetValue(
                                plotterFactionId, out pf))
                            pf.DiplomaticTrust = Math.Max(-100,
                                pf.DiplomaticTrust - 35);
                        Officer plotRuler2 =
                            state.RulerOf(plotterFactionId);
                        if (plotRuler2 != null)
                            state.RecordBetrayal(plotRuler2.id, 18,
                                "trust_reason_plot");
                        foreach (FactionState other in
                                 state.Factions.Values)
                            if (other.Id != plotterFactionId &&
                                other.Id != "Neutral" && other.Alive)
                                state.AddRelation(plotterFactionId,
                                    other.Id, -15);
                    }
                    else
                    {
                        // 미발각: 파기 적대감이 크게 줄어듦
                        state.AddRelation(holderFaction,
                            originFaction, -10);
                    }
                }
            }
            string msg = L.F(detected
                    ? "plot_divorce_detected"
                    : "plot_divorce_done",
                L.Name(executor), womanName,
                holder != null ? L.Name(holder) : "",
                marriageAllianceBroken
                    ? L.Get("plot_divorce_alliance_broken") : "");
            state.AddLog(msg);
            state.Alerts.Add(msg);
            return msg;
        }

        public static string ServantDisplayName(
            HouseholdServantRecord servant)
        {
            if (servant == null) return "";
            return L.IsEnglish ? servant.NameEn ?? ""
                : servant.NameKo ?? "";
        }

        /// <summary>장수의 전체 자녀 수(배우자·하녀 자식 포함).</summary>
        public static int ChildrenCountOf(GameState state,
            string holderOfficerId)
        {
            if (state == null ||
                string.IsNullOrEmpty(holderOfficerId)) return 0;
            int n = 0;
            foreach (ChildRecord c in state.OfficerChildren)
                if (c != null &&
                    c.FatherOfficerId == holderOfficerId) n++;
            return n;
        }

        private static bool HeirBlocked(GameState state,
            string holderOfficerId, int lastAttemptTurn, int dueTurn,
            bool atChildCap)
        {
            if (state == null ||
                string.IsNullOrEmpty(holderOfficerId) || atChildCap ||
                dueTurn >= 0 ||
                state.TurnCount - lastAttemptTurn < HeirCooldownMonths ||
                state.DeadOfficers.Contains(holderOfficerId) ||
                state.PrisonerOf.ContainsKey(holderOfficerId) ||
                EconomyUnits.StaminaOf(state, holderOfficerId) <
                    HeirStaminaCost)
                return true;
            if (ChildrenCountOf(state, holderOfficerId) >=
                    MaxChildrenPerOfficer)
                return true;
            Officer holder;
            if (state.Data == null ||
                !state.Data.OfficerById.TryGetValue(holderOfficerId,
                    out holder))
                return true;
            int age = state.AgeOf(holder);
            return age > 55;
        }

        // 배우자 나이. 여성 장수 본인이면 장수 데이터의 실제
        // 나이를 쓰고, 일반 여성은 나이 기록이 없어 맞이한
        // 시점(SinceTurn)의 추정 나이에서 경과 연수를 더합니다.
        // 추정 나이: 부인 24~35세, 성인 딸 16~24세(신원 해시로
        // 결정적이라 저장 형식을 바꾸지 않아도 같은 값이 나옵니다).
        public static int SpouseAge(GameState state,
            SpouseRecord spouse)
        {
            if (state == null || spouse == null) return -1;
            Officer officer;
            if (!string.IsNullOrEmpty(spouse.SpouseOfficerId) &&
                state.Data != null &&
                state.Data.OfficerById.TryGetValue(
                    spouse.SpouseOfficerId, out officer))
            {
                int age = state.AgeOf(officer);
                if (age >= 0) return age;
            }
            return EstimatedWomanAge(state, spouse.Kind,
                spouse.SpouseNameKo + "|" + spouse.OriginNameKo +
                "|" + spouse.OriginOfficerId + "|" +
                spouse.FaceSeed, spouse.SinceTurn);
        }

        public static int ServantAge(GameState state,
            HouseholdServantRecord servant)
        {
            if (state == null || servant == null) return -1;
            return EstimatedWomanAge(state, servant.Kind,
                servant.NameKo + "|" + servant.OriginNameKo +
                "|" + servant.FaceSeed, servant.SinceTurn);
        }

        private static int EstimatedWomanAge(GameState state,
            string kind, string identityKey, int sinceTurn)
        {
            int h = Math.Abs(StableHash(identityKey ?? ""));
            int baseAge = kind == "daughter"
                ? 16 + h % 9          // 성인 딸 16~24세
                : 24 + h % 12;        // 부인 24~35세
            int elapsedYears = Math.Max(0,
                state.TurnCount - sinceTurn) / 12;
            return baseAge + elapsedYears;
        }

        public static bool CanStartHeirAttempt(GameState state,
            SpouseRecord spouse)
        {
            return spouse != null &&
                SpouseAge(state, spouse) <= FemaleFertilityMaxAge &&
                !HeirBlocked(state,
                spouse.HolderOfficerId, spouse.LastHeirAttemptTurn,
                spouse.HeirDueTurn,
                spouse.Children >= MaxChildrenPerSpouse);
        }

        public static bool CanStartHeirAttempt(GameState state,
            HouseholdServantRecord servant)
        {
            return servant != null &&
                ServantAge(state, servant) <= FemaleFertilityMaxAge &&
                !HeirBlocked(state,
                servant.HolderOfficerId, servant.LastHeirAttemptTurn,
                servant.HeirDueTurn, false);
        }

        public static string HeirButtonLabel(GameState state,
            string womanName, int lastAttemptTurn, int dueTurn,
            bool canStart)
        {
            string name = string.IsNullOrEmpty(womanName)
                ? L.Get("heir_attempt_household") : womanName;
            if (state != null && dueTurn >= 0)
                return L.F("heir_attempt_pending", name,
                    Math.Max(0, dueTurn - state.TurnCount));
            if (canStart)
                return L.F("heir_attempt_button", name,
                    HeirStaminaCost);
            int cooldown = state == null ? 0 :
                HeirCooldownMonths -
                (state.TurnCount - lastAttemptTurn);
            if (cooldown > 0 && lastAttemptTurn > -900)
                return L.F("heir_attempt_cooldown", name, cooldown);
            return L.F("heir_attempt_unavailable", name);
        }

        private static string StartHeirAttempt(GameState state,
            string holderOfficerId, int chance, Random rng,
            Action<int, bool, string> apply, bool quiet = false)
        {
            if (rng == null) rng = new Random();
            Officer holder;
            if (state == null || state.Data == null ||
                !state.Data.OfficerById.TryGetValue(holderOfficerId,
                    out holder))
                return "";
            // 매달 판정이라 AI 자동 시도는 기력을 쓰지 않고
            // 로그도 남기지 않습니다(임신/출산 때만 알립니다).
            if (!quiet)
                EconomyUnits.SpendStamina(state, holder,
                    HeirStaminaCost, rng);
            bool success = rng.Next(1000) < Math.Max(5,
                Math.Min(20, chance));
            // 남성/여성은 임신 시점에 정해집니다.
            string gender = rng.Next(2) == 0 ? "male" : "female";
            apply(state.TurnCount, success, gender);
            if (quiet) return "";
            string msg = L.F("heir_attempt_started", L.Name(holder));
            state.AddLog(msg);
            string factionId;
            if (state.OfficerFaction.TryGetValue(holderOfficerId,
                    out factionId) &&
                factionId == state.PlayerFactionId)
                state.Alerts.Add(msg);
            return msg;
        }

        /// <summary>
        /// 배우자와의 가문 자손 잇기를 플레이어/AI 선택으로 시작합니다.
        /// 성적 대화/연출 없이 기력·쿨다운·화면 밖 결과 확률만 둡니다.
        /// </summary>
        public static string TryStartHeirAttempt(GameState state,
            SpouseRecord spouse, Random rng, bool quiet = false)
        {
            if (!CanStartHeirAttempt(state, spouse)) return "";
            int chance = spouse.Rank == "primary"
                ? MonthlyConceptionPrimary
                : MonthlyConceptionSecondary;
            if (EffectiveSpouseCharm(state, spouse) >= 80)
                chance += 3;
            // 여성 무장 배우자는 하한 보장과 장수 자질로
            // 랜덤 하녀보다 자손 잇기에 유리합니다.
            if (IsOfficerSpouse(spouse)) chance += 3;
            else if (EffectiveSpouseIntelligence(state, spouse) >= 70 &&
                     EffectiveSpousePolitics(state, spouse) >= 70)
                chance += 3;
            return StartHeirAttempt(state, spouse.HolderOfficerId,
                chance, rng, (turn, success, gender) =>
                {
                    spouse.LastHeirAttemptTurn = turn;
                    // 임신하면 9개월 뒤 출산, 아니면 다음 달에
                    // 다시 시도합니다(AI 자동은 조용히 넘어감).
                    spouse.HeirDueTurn = success
                        ? turn + HeirDueMonths
                        : quiet ? -1 : turn + 1;
                    spouse.HeirWillSucceed = success;
                    spouse.HeirGender = gender;
                }, quiet);
        }

        /// <summary>
        /// 하녀와의 가문 자손 잇기를 선택으로 시작합니다. 자식이
        /// 생기면 측실로 승격되고, 아니면 하녀로 계속 남습니다.
        /// </summary>
        public static string TryStartHeirAttempt(GameState state,
            HouseholdServantRecord servant, Random rng,
            bool quiet = false)
        {
            if (!CanStartHeirAttempt(state, servant)) return "";
            int chance = MonthlyConceptionServant + (Math.Min(
                CommonWomanProfile.CommonCharmCap,
                servant.Charm) >= 80 ? 3 : 0);
            return StartHeirAttempt(state, servant.HolderOfficerId,
                chance, rng, (turn, success, gender) =>
                {
                    servant.LastHeirAttemptTurn = turn;
                    servant.HeirDueTurn = success
                        ? turn + HeirDueMonths
                        : quiet ? -1 : turn + 1;
                    servant.HeirWillSucceed = success;
                    servant.HeirGender = gender;
                }, quiet);
        }

        private static bool IsPlayerHolder(GameState state,
            string holderOfficerId)
        {
            string factionId;
            return state != null &&
                state.OfficerFaction.TryGetValue(holderOfficerId ?? "",
                    out factionId) &&
                factionId == state.PlayerFactionId;
        }

        private static void NotifyHeirFailure(GameState state,
            string holderOfficerId)
        {
            Officer holder;
            string holderName = state != null && state.Data != null &&
                state.Data.OfficerById.TryGetValue(
                    holderOfficerId ?? "", out holder)
                ? L.Name(holder) : "";
            string msg = L.F("heir_attempt_failed", holderName);
            state.AddLog(msg);
            if (IsPlayerHolder(state, holderOfficerId))
                state.Alerts.Add(msg);
        }

        /// <summary>
        /// 같은 세력 안에서 성인 딸이 있는 장수가 세력 내 장수와
        /// 혼인을 맺어 주는 월간 판정(AI 세력만, 플레이어 세력은
        /// 수동 제안). 나이대가 다양해 딸이 장성한 가문이 있으면
        /// 미혼 장수부터 짝을 찾습니다. 아버지마다 월 1.5%만
        /// 주선이 오가 한꺼번에 전부 혼인하지는 않습니다.
        /// </summary>
        public static void ProcessIntraFactionDaughterMarriages(
            GameState state, Random rng)
        {
            if (state == null || state.Data == null || rng == null)
                return;
            var byFaction =
                new Dictionary<string, List<Officer>>();
            foreach (KeyValuePair<string, string> kv in
                     state.OfficerFaction)
            {
                if (string.IsNullOrEmpty(kv.Value) ||
                    kv.Value == state.PlayerFactionId ||
                    state.DeadOfficers.Contains(kv.Key) ||
                    state.PrisonerOf.ContainsKey(kv.Key))
                    continue;
                Officer o;
                if (!state.Data.OfficerById.TryGetValue(kv.Key,
                        out o) || o == null)
                    continue;
                List<Officer> list;
                if (!byFaction.TryGetValue(kv.Value, out list))
                    byFaction[kv.Value] = list =
                        new List<Officer>();
                list.Add(o);
            }
            foreach (KeyValuePair<string, List<Officer>> kv in
                     byFaction)
            {
                var usedSuitors = new HashSet<string>();
                foreach (Officer father in kv.Value)
                {
                    if (!HasAdultDaughter(state, father) ||
                        rng.Next(1000) >= 15)
                        continue;
                    Officer best = null;
                    int bestScore = int.MinValue;
                    foreach (Officer suitor in kv.Value)
                    {
                        if (suitor.id == father.id ||
                            usedSuitors.Contains(suitor.id) ||
                            IsFemaleOfficer(suitor.id))
                            continue;
                        int age = state.AgeOf(suitor);
                        if (age >= 0 && (age < 16 || age > 55))
                            continue;
                        bool sibling = false;
                        foreach (ChildRecord c in
                                 state.OfficerChildren)
                            if (c != null &&
                                c.FatherOfficerId == father.id &&
                                c.OfficerId == suitor.id)
                            {
                                sibling = true;
                                break;
                            }
                        if (sibling) continue;
                        int score =
                            (SpousesOf(state, suitor.id).Count == 0
                                ? 1000 : 0) +
                            OfficerLife.Affinity(state, suitor.id,
                                father.id) +
                            (suitor.stats != null
                                ? suitor.stats.charm : 0);
                        if (score > bestScore)
                        {
                            bestScore = score;
                            best = suitor;
                        }
                    }
                    if (best == null) continue;
                    if (rng.Next(100) >= MarriageProposalChance(
                            state, best.id, father.id))
                        continue;
                    string daughterName =
                        DaughterDisplayName(state, father);
                    string rank = HasPrimary(state, best.id)
                        ? "secondary" : "primary";
                    string note = Marry(state, best.id, father.id,
                        kv.Key, "daughter", rank, false);
                    AdjustFamilyBond(state, father.id, 20);
                    state.AddLoyalty(best.id, 3);
                    OfficerLife.AddAffinity(state, best.id,
                        father.id, 10);
                    usedSuitors.Add(best.id);
                    state.AddLog(L.F("affinity_marriage_accepted",
                        L.Name(best), L.Name(father), daughterName,
                        RankName(rank)) + note);
                }
            }
        }

        /// <summary>
        /// 월말 처리. AI 장수는 매달 자손 잇기를 판정하고(월간
        /// 임신 확률 적용), 플레이어 장수는 선택해 시작한 건만
        /// 판정합니다. 임신하면 9개월 뒤 화면 밖 가문 이벤트로
        /// 출산이 전해집니다.
        /// </summary>
        public static void ProcessMonthly(GameState state, Random rng)
        {
            if (state == null || rng == null) return;

            // 자식이 16세가 되면 후계 후보로 성장합니다. 예상
            // 능력치는 출산 시 유전으로 확정된 값을 그대로 씁니다.
            foreach (ChildRecord child in
                     new List<ChildRecord>(state.OfficerChildren))
            {
                if (child == null || child.Matured ||
                    state.TurnCount - child.BirthTurn <
                        ChildMatureMonths)
                    continue;
                child.Matured = true;
                Officer newOfficer = EnsureChildOfficer(state, child);
                string fatherFaction;
                if (newOfficer != null &&
                    !state.DeadOfficers.Contains(child.OfficerId) &&
                    !state.PrisonerOf.ContainsKey(child.OfficerId) &&
                    !state.OfficerFaction.ContainsKey(child.OfficerId) &&
                    state.OfficerFaction.TryGetValue(
                        child.FatherOfficerId ?? "",
                        out fatherFaction) &&
                    !string.IsNullOrEmpty(fatherFaction))
                {
                    state.JoinFaction(child.OfficerId,
                        fatherFaction, 80);
                    string fatherCity;
                    CityState cityState;
                    if (state.OfficerCity.TryGetValue(
                            child.FatherOfficerId ?? "",
                            out fatherCity) &&
                        state.Cities.TryGetValue(fatherCity,
                            out cityState) &&
                        cityState.OwnerFactionId == fatherFaction)
                        state.OfficerCity[child.OfficerId] =
                            fatherCity;
                }
                Officer father;
                string fatherName = state.Data != null &&
                    state.Data.OfficerById.TryGetValue(
                        child.FatherOfficerId ?? "", out father)
                    ? L.Name(father) : "";
                string matureMsg = L.F("child_matured", fatherName,
                    ChildDisplayName(child), ChildGenderName(child),
                    child.Potential, ChildStatsText(child));
                state.AddLog(matureMsg);
                if (IsPlayerHolder(state, child.FatherOfficerId))
                    state.Alerts.Add(matureMsg);
            }

            // AI 장수도 드물게 자기 하녀를 같은 세력 장수에게 혼인
            // 제안해 인척 관계를 만듭니다(플레이어 장수는 수동 선택).
            foreach (HouseholdServantRecord sv in
                     new List<HouseholdServantRecord>(
                         state.OfficerServants))
            {
                if (sv == null ||
                    IsPlayerHolder(state, sv.HolderOfficerId) ||
                    rng.Next(100) >= 3)
                    continue;
                List<Officer> candidates =
                    ServantMarriageCandidates(state,
                        sv.HolderOfficerId);
                if (candidates.Count == 0) continue;
                Officer target = candidates[0];
                TryProposeServantMarriage(state, sv, target.id,
                    HasPrimary(state, target.id)
                        ? "secondary" : "primary", rng);
            }


            // AI 장수도 드물게 자기 측실을 같은 세력 장수에게 혼인
            // 제안해 인척 관계를 만듭니다(정실은 제외).
            foreach (SpouseRecord sp in
                     new List<SpouseRecord>(state.OfficerSpouses))
            {
                if (sp == null || sp.Rank == "primary" ||
                    IsPlayerHolder(state, sp.HolderOfficerId) ||
                    rng.Next(100) >= 2)
                    continue;
                List<Officer> candidates =
                    ServantMarriageCandidates(state,
                        sp.HolderOfficerId);
                if (candidates.Count == 0) continue;
                Officer target = candidates[0];
                TryProposeConcubineMarriage(state, sp, target.id,
                    HasPrimary(state, target.id)
                        ? "secondary" : "primary", rng);
            }

            // 같은 세력 안 성인 딸 혼인 주선(AI 세력).
            ProcessIntraFactionDaughterMarriages(state, rng);

            // 주점에서 공짜로 배우자가 생기는 경로는 없습니다.
            // 소국 장수는 약탈 같은 행위를 자주 선택하고 그
            // 결과(상인 가족 처우 등)로 배우자를 얻습니다.
            // (TaxCaravanSystem.ProcessMonthlyRaids)

            // AI 장수는 매달 시도합니다(플레이어 장수는 수동 선택).
            // 부인이 여럿이면 배우자마다 따로 판정해 자식이
            // 많아질 수 있습니다. 월간 임신 확률과 배우자당 2명·
            // 장수당 총 3명 상한으로 폭증을 막고, 확률은 세력
            // 크기와 무관하게 같습니다.
            var monthlyRolls = new Dictionary<string, int>();
            foreach (SpouseRecord r in
                     new List<SpouseRecord>(state.OfficerSpouses))
            {
                if (r == null || IsPlayerHolder(state, r.HolderOfficerId) ||
                    !CanStartHeirAttempt(state, r))
                    continue;
                int rolls;
                monthlyRolls.TryGetValue(r.HolderOfficerId,
                    out rolls);
                if (rolls >= 2) continue;
                monthlyRolls[r.HolderOfficerId] = rolls + 1;
                TryStartHeirAttempt(state, r, rng, true);
            }
            foreach (HouseholdServantRecord sv in
                     new List<HouseholdServantRecord>(
                         state.OfficerServants))
            {
                if (sv == null ||
                    IsPlayerHolder(state, sv.HolderOfficerId) ||
                    !CanStartHeirAttempt(state, sv))
                    continue;
                int rolls;
                monthlyRolls.TryGetValue(sv.HolderOfficerId,
                    out rolls);
                if (rolls >= 2) continue;
                monthlyRolls[sv.HolderOfficerId] = rolls + 1;
                TryStartHeirAttempt(state, sv, rng, true);
            }

            // 선택해 시작한 배우자 자손 잇기 결과
            foreach (SpouseRecord r in
                     new List<SpouseRecord>(state.OfficerSpouses))
            {
                if (r == null || r.HeirDueTurn < 0 ||
                    state.TurnCount < r.HeirDueTurn)
                    continue;
                bool success = r.HeirWillSucceed &&
                    r.Children < MaxChildrenPerSpouse &&
                    ChildrenCountOf(state, r.HolderOfficerId) <
                        MaxChildrenPerOfficer;
                r.HeirDueTurn = -1;
                r.HeirWillSucceed = false;
                string heirGender = r.HeirGender;
                r.HeirGender = "";
                if (!success)
                {
                    NotifyHeirFailure(state, r.HolderOfficerId);
                    continue;
                }
                bool twins = rng.Next(1000) < TwinChancePermille;
                r.Children += twins ? 2 : 1;
                Officer holder;
                string holderName = state.Data != null &&
                    state.Data.OfficerById.TryGetValue(
                        r.HolderOfficerId ?? "", out holder)
                    ? L.Name(holder) : "";
                r.HeirGender = heirGender;
                ChildRecord child = RegisterChild(state, r, rng);
                ChildRecord twin = null;
                if (twins)
                {
                    // 둘째 성별은 따로 정해집니다.
                    r.HeirGender = "";
                    twin = RegisterChild(state, r, rng);
                }
                r.HeirGender = "";
                int potential = child != null ? child.Potential
                    : ChildPotential(state, r);
                string msg = L.F("marriage_child_born", holderName,
                    RankName(r.Rank), r.Children, potential) +
                    ChildBirthSuffix(child) +
                    (twins ? L.Get("twin_born") +
                        ChildBirthSuffix(twin) : "");
                state.AddLog(msg);
                if (!state.DeadOfficers.Contains(r.HolderOfficerId) &&
                    !state.PrisonerOf.ContainsKey(r.HolderOfficerId))
                    state.AddLoyalty(r.HolderOfficerId, 1);
                if (IsPlayerHolder(state, r.HolderOfficerId))
                    state.Alerts.Add(msg);
                if (!string.IsNullOrEmpty(r.OriginOfficerId))
                    state.OfficerFamilyBond[r.OriginOfficerId] =
                        Math.Max(-100, Math.Min(100,
                            SpyStakeDuel.FamilyBondOf(state,
                                r.OriginOfficerId) + 5 +
                                (EffectiveSpousePolitics(state, r) >= 80
                                    ? 2 : 0) +
                                (IsOfficerSpouse(r) ? 3 : 0)));
            }

            // 하녀 가사 절약 + 선택해 시작한 자손 잇기 결과.
            // 자식이 생기면 측실로 승격되고, 아니면 하녀로 남습니다.
            foreach (HouseholdServantRecord sv in
                     new List<HouseholdServantRecord>(
                         state.OfficerServants))
            {
                if (sv == null) continue;
                if (!state.DeadOfficers.Contains(sv.HolderOfficerId) &&
                    !state.PrisonerOf.ContainsKey(sv.HolderOfficerId) &&
                    sv.Housekeeping >= 60 &&
                    rng.Next(100) < (sv.Housekeeping - 50) / 5)
                    state.AddPersonalGold(sv.HolderOfficerId, 5);
                if (sv.HeirDueTurn < 0 ||
                    state.TurnCount < sv.HeirDueTurn)
                    continue;
                bool success = sv.HeirWillSucceed &&
                    ChildrenCountOf(state, sv.HolderOfficerId) <
                        MaxChildrenPerOfficer;
                sv.HeirDueTurn = -1;
                sv.HeirWillSucceed = false;
                string heirGender = sv.HeirGender;
                sv.HeirGender = "";
                if (!success)
                {
                    NotifyHeirFailure(state, sv.HolderOfficerId);
                    continue;
                }
                state.OfficerServants.Remove(sv);
                state.OfficerSpouses.Add(new SpouseRecord
                {
                    HolderOfficerId = sv.HolderOfficerId,
                    OriginOfficerId = "",
                    SpouseOfficerId = "",
                    SpouseNameKo = sv.NameKo ?? "",
                    SpouseNameEn = sv.NameEn ?? "",
                    OriginNameKo = sv.OriginNameKo ?? "",
                    OriginNameEn = sv.OriginNameEn ?? "",
                    OriginFactionId = "",
                    Kind = sv.Kind,
                    Rank = "secondary",
                    // 나이 추정이 이어지도록 원래 맞이한 시점 유지
                    SinceTurn = sv.SinceTurn,
                    Children = 1,
                    FaceSeed = sv.FaceSeed,
                    Charm = sv.Charm,
                    Intelligence = sv.Intelligence,
                    Politics = sv.Politics,
                    Housekeeping = sv.Housekeeping,
                    LastHeirAttemptTurn = sv.LastHeirAttemptTurn,
                    HeirDueTurn = -1,
                    HeirWillSucceed = false,
                });
                Officer holder;
                string holderName = state.Data != null &&
                    state.Data.OfficerById.TryGetValue(
                        sv.HolderOfficerId ?? "", out holder)
                    ? L.Name(holder) : "";
                bool twins = rng.Next(1000) < TwinChancePermille;
                if (twins)
                    state.OfficerSpouses[
                        state.OfficerSpouses.Count - 1].Children = 2;
                sv.HeirGender = heirGender;
                ChildRecord child = RegisterChild(state, sv, rng);
                ChildRecord twin = null;
                if (twins)
                {
                    sv.HeirGender = "";
                    twin = RegisterChild(state, sv, rng);
                }
                string msg = L.F("servant_child_promoted",
                    holderName, ServantDisplayName(sv),
                    child != null ? child.Potential
                        : ChildPotential(state, sv)) +
                    ChildBirthSuffix(child) +
                    (twins ? L.Get("twin_born") +
                        ChildBirthSuffix(twin) : "");
                state.AddLog(msg);
                state.AddLoyalty(sv.HolderOfficerId, 2);
                if (IsPlayerHolder(state, sv.HolderOfficerId))
                    state.Alerts.Add(msg);
            }
        }
    }
}
