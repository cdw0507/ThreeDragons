#!/usr/bin/env python3
"""ThreeDragons 혼인/자녀/소국 생존 시뮬레이션 (행위 기반 재설계).

가상 확률 보너스는 없습니다. 모든 세력에 같은 정해진 결과 확률을
씁니다: 상인 가족 동행 35%, 포로 가문 이벤트 30%(멸망 70%),
가족 강탈은 신뢰도·매력만으로 결정, 출산은 매달 시도해
월간 임신 확률 정실 1.2%/측실 0.9%(배우자당 2명·장수당 3명 상한).
쌍둥이는 출산 시 1.5% 확률로 태어나며 자녀 상한을 한 명
초과할 수 있습니다. 여성 가임 기간은 40세까지이며, 배우자 나이는 맞이한 시점에
부인 24~35세·성인 딸 16~24세로 추정해 경과 연수를 더합니다
(MarriageSystem.SpouseAge 근사).

소국이 배우자를 더 얻는 경로는 행위 빈도입니다:
- 장수 부족 압박(6명 이하 30, 10명 24, 16명 18, 25명 12,
  40명 6)이 클수록, 신뢰도가 낮을수록, 미혼일수록 AI 장수가
  중립지역 상인 약탈/조세 행렬 약탈을 자주 선택합니다
  (GameState.RaidActionChance와 동일식, 세력당 월 상한
  1+장수/25, 최대 4회).
- 약탈 대상은 적국 최우선(신뢰도 무하락), 다음 중립지역
  상인단(85%), 그다음 평화 타국입니다. 시뮬레이션에서는
  적국 35%/중립·평화 65%로 근사합니다.
- 도시 백성 약탈: AI 약탈 행위의 40%가 백성 대상이지만
  대상 도시는 인접 적국>중립>평화 순으로 고르고 자국 백성은
  신뢰도 40 미만·소지금 50 이상일 때 8%만, 관청에서 먼
  백성(순찰 45명 이하)만 노립니다(TaxCaravan 조정).
  순찰에게 지면 소지금 전액 몰수, 소지금 50 미만이면 감옥
  구속(자국·중립·평화 3개월, 적국 무기한이라 약 6개월 뒤
  몸값/해방 근사). 수감자가 장수/8(최소 1) 이상이면 그 달
  약탈을 쉬어 소국 장수가 다 감옥 가지 않게 합니다.
  --old-ai로 구방식(자국 40%·관청 근처 포함·구속 없음)과
  같은 시드 비교합니다.
- 약탈 승리 시 금·사병 흡수, 가족 동행 시 처우로 배우자 획득.
  중립/평화 대상이면 행위자 신뢰도 -8, 군주 -5.
- 구품관인법: 칭왕 이상은 관직 정원(품계 안 장수수의 2/3,
  높은 계급일수록 희소)이 장수수보다 적고 승진 심사가
  공적+(신뢰도-60)*4라 신뢰도 낮으면 공적을 쌓아도 밀립니다.
  품계 안 녹봉 1품 88~9품 24, 무품 8. 칭왕 이하는 정원 없이
  공적만으로 진급(녹봉 12~62)해 신뢰도가 낮아도 막히지
  않습니다. 약탈 확률에서 매력 직접 항은 제거했고, 동인은
  필요(장수 부족·미혼·개인돈 부족)와 잃을 관직입니다:
  칭왕 이상 품계 안/진급 앞둔 장수는 신뢰도를 지키려
  자제하고, 소국은 자제할 이유가 없어 더 자주 약탈합니다.
  (가족 처우 확률에만 신뢰도·매력이 남습니다.)
- 부인이 여럿이면 배우자마다 매달 따로 임신 판정을 굴려
  자식이 많아질 수 있습니다(배우자당 2명·장수당 총 3명 상한).
- 혼인율 분해(2026-12-16 진단): 소국은 약탈/장수·년이
  대국의 약 5배인데도 혼인률(배우자 1명 이상 비율)은
  10년 1.6배에 그쳤습니다. 이유는 (1) 세력당 월 상한
  1회가 소국에만 걸리고, (2) 약탈 배우자가 이미 기혼인
  장수에게 반복 배정돼 처/장수만 오르고 혼인률은 포화되며,
  (3) 대국은 성인 딸 주선이 아버지 수에 비례해 장수당
  같은 속도로 미혼자를 결혼시키고, (4) 시뮬레이터에만 있던
  무작위 혼인·군주 포로 경로가 전 세력 혼인률을 끌어올려
  비율을 압축했습니다. 미혼자를 정렬로 앞세우는 방식은
  부자연스러워 제거했습니다. 대신 필요·유인으로 갈립니다:
  처 없는 장수는 가문·후계 필요로 약탈 동기가 높고(장수
  부족한 소국에서는 정상 혼인 경로가 없어 동기가 그대로
  약탈로 이어짐), 가족 동행 상단·여자 백성을 골라 노리며
  정실·측실로 들이는 경우도 많습니다. 기혼자는 돈·사병이
  부족할 때만 다른 목표로 움직이고 충분하면 자제합니다.
  무관급(무력>지력) 중 신뢰도 하락을 신경 쓰지 않는 소국
  무장은 타국/중립 약탈 기회를 더 찾아다니고, 문관급은
  무력이 낮아 약탈 전투 실패가 잦습니다. 시뮬레이터 전용
  경로는 기본 끕니다(SIM_ONLY_PATHS=1로 재현).
- 같은 세력 안 성인 딸 혼인: 36세 이상 장수 중 55%가 성인
  딸 보유(HasAdultDaughter 근사), 아버지마다 월 1.5% 주선,
  성립 확률 약 50%(MarriageProposalChance 근사), 미혼 장수
  우선. 딸 혼인은 배우자만 늘리고 장수수는 늘리지 않습니다.
- 신뢰도 회복 월 +1/3개월(상한 70) 근사.

전쟁 생존: 각 세력은 이웃 세력 전력(도시·장수·사병·자금)과
비교한 월간 멸망 위험을 받습니다. 약탈로 얻은 사병·자금은
전력을 올려 생존에 기여하고, 자녀 장수는 16년 뒤에야 장수풀에
합류하므로 초기 생존은 약탈 보상과 지형·동맹이 좌우합니다.
동맹 보호는 국가 신뢰도가 높을수록 큽니다.

사용법: python3 tools/simulate_marriage.py [--seeds 300] [--years 30]
"""
import argparse, math, os, random, statistics
CAP_MODE=os.environ.get('CAP_MODE','faction')  # faction|none
UNMARRIED_BONUS=int(os.environ.get('UNMARRIED_BONUS','2'))
UNMARRIED_FIRST=os.environ.get('UNMARRIED_FIRST','0')=='1'  # 구방식 재현용
NEED_UNMARRIED=int(os.environ.get('NEED_UNMARRIED','4'))
FAMILY_TARGET_UNMARRIED=float(os.environ.get('FAMILY_TARGET_UNMARRIED','0.60'))
FAMILY_TARGET_MARRIED=float(os.environ.get('FAMILY_TARGET_MARRIED','0.25'))
SEIZE_NEED=int(os.environ.get('SEIZE_NEED','15'))
MARRIED_FEMALE=float(os.environ.get('MARRIED_FEMALE','0.20'))
DAUGHTER_UNMARRIED_FIRST=os.environ.get('DAUGHTER_UNMARRIED_FIRST','1')=='1'
SIM_ONLY_PATHS=os.environ.get('SIM_ONLY_PATHS','0')=='1'  # 게임에 없는 군주포로/무작위 혼인

FACTION_SIZES = [90, 70, 60, 55, 50, 45, 40, 35, 30, 25, 20, 15, 10, 8]

def scarcity_pressure(officers):
    if officers <= 0: return 0
    return (30 if officers <= 6 else 24 if officers <= 10 else
            18 if officers <= 16 else 12 if officers <= 25 else
            6 if officers <= 40 else 0)

def charm_bias(charm):
    return round((charm - 50) / 2)  # 매력 0:-25, 50:0, 100:+25

MERIT_THRESHOLDS = [0, 50, 120, 250, 450, 750]

def merit_tier(merit):
    tier = 0
    for i, t in enumerate(MERIT_THRESHOLDS):
        if merit >= t:
            tier = i
    return tier

def rank_slots(officers, tier):
    return max(1, {1: officers * 2 // 3, 2: officers // 2,
                   3: officers // 3, 4: officers // 6}.get(
                       tier, officers // 12))

def assign_grades(f):
    """구품관인법 근사: 공적으로 직급 후보를 먼저 정하고,
    후보가 정원보다 많으면 경쟁구도(competition=True).
    officers[0]=군주 제외, 심사 공적+(신뢰도-60)*4."""
    for o in f.officers:
        o.grade = 0
        o.rank_tier = merit_tier(o.merit)
        o.competition = False
    if f.title_rank < 1 or not f.officers:
        return
    f.officers[0].grade = 1
    n = len(f.officers)
    pool = sorted(f.officers[1:],
                  key=lambda o: -(o.merit + (o.trust - 60) * 4))
    candidates = {t: sum(1 for o in pool
                         if merit_tier(o.merit) >= t)
                  for t in range(1, 6)}
    ahead = {t: 0 for t in range(1, 6)}
    for o in pool:
        tier = merit_tier(o.merit)
        o.competition = (tier >= 1 and
                         candidates[tier] > rank_slots(n, tier))
        o.rank_tier = 0
        for t in range(tier, 0, -1):
            if ahead[t] < rank_slots(n, t):
                o.rank_tier = t
                o.ahead = ahead[t]
                break
        if o.rank_tier:
            upper = o.ahead * 2 < rank_slots(n, o.rank_tier)
            o.grade = {5: 1 if upper else 2, 4: 3 if upper else 4,
                       3: 5 if upper else 6, 2: 7}.get(
                           o.rank_tier, 8 if upper else 9)
        for t in range(1, tier + 1):
            ahead[t] += 1

def salary_of(f, o):
    if f.title_rank >= 1:
        return 96 - o.grade * 8 if o.grade else 8
    return 12 + merit_tier(o.merit) * 10

def low_rank_poor_warrior(o):
    # GameState.IsLowRankPoorWarrior와 동일: 직급 낮고
    # (종사·부장) 돈 적고(개인돈 80 미만) 무력>지력.
    return (o.might > o.intel and o.personal < 80 and
            o.rank_tier <= 1)

def commoner_raid_preference(o):
    # GameState.CommonerRaidPreference와 동일(%)
    if low_rank_poor_warrior(o):
        return 75
    if o.might > o.intel and o.personal < 80:
        return 55
    if o.rank_tier >= 3 and o.personal >= 150:
        return 20
    return 40

def raid_action_chance(o, f, officers):
    # GameState.RaidActionChance와 동일식(매력 직접 항 없음)
    # 필요 기반 동기: 처가 없으면 가문·후계 필요로 약탈
    # 동기가 높고(나이 들수록 더), 처가 여럿이면 포화.
    # 기혼자는 돈·사병이 부족할 때만 다른 목표로 움직이고,
    # 둘 다 충분하면 위험을 감수할 이유가 없어 자제합니다.
    # 정렬로 미혼자를 앞세우지 않고 각자 확률로 자원합니다.
    if o.spouses == 0:
        need = NEED_UNMARRIED + (2 if o.age >= 32 else 0)
    elif o.spouses == 1 and children_of(o) < 2:
        need = 1
    elif o.spouses >= 2:
        need = -2
    else:
        need = 0
    satiated = (o.spouses > 0 and o.personal >= 150 and
                o.private >= 1000)
    # 가문 필요만으로 약탈하지는 않습니다. 대국 미혼자는
    # 딸 주선 등 정상 혼인 경로를 기다릴 수 있어 필요 동기가
    # 약하게 작용하고, 장수가 부족한 소국에서는 정상 경로가
    # 없어 필요 동기가 그대로 약탈로 이어집니다.
    pressure = scarcity_pressure(officers)
    if need > 0:
        need = need if pressure >= 12 else \
            max(1, need // 2) if pressure >= 6 else 1
    # 무관급(무력>지력)은 전투 자신감으로, 문관급은
    # 무력이 낮아 약탈을 꺼립니다. 신뢰도 하락을 신경
    # 쓰지 않는(신뢰도 낮은) 소국 무장이 가장 자주 나섭니다.
    warrior = max(-3, min(3, int(o.might - o.intel) // 10))
    if warrior > 0 and pressure >= 12 and o.trust < 50:
        warrior += 2  # 타국/중립 약탈 기회를 더 찾아다님
    # 직급 낮고 돈 적은 무장은 녹봉이 적고 잃을 직급도
    # 작아 민간인 약탈 유인이 큼(경쟁구도 상한은 아래 유지)
    low_rank_poor = 4 if low_rank_poor_warrior(o) else 0
    c = (1 + pressure // 3 +
         max(0, 60 - o.trust) // 8 + need + warrior +
         low_rank_poor +
         (2 if o.personal < 80 else 0) +
         (1 if o.private < 600 else 0) +
         (-3 if satiated else 0))
    if (f.title_rank >= 1 and f.officers and
            o is not f.officers[0] and o.competition):
        # 경쟁구도 장수는 신뢰도 저하가 곧 탈락이라 약탈을
        # 사실상 하지 않음(신뢰도 35 미만도 최대 3%)
        stake = (10 - o.grade) // 2 + 6 if o.grade else 6
        if o.trust >= 50:
            stake += 2
        c = min(c - stake, 3 if o.trust < 35 else 1)
    return max(0, min(25, c))

def family_seize_chance(trust, charm):
    # GameState.FamilySeizeChance 평균 kind 근사
    return max(5, min(88, 88 - trust - charm_bias(charm)))

def add_spouse(o, rng=None, month=0, kind=None):
    o.spouses += 1
    o.spouse_children.append(0)
    # 배우자 나이 추정: 부인 24~35세, 성인 딸 16~24세.
    # kind 미정이면 부인/딸 반반으로 봅니다.
    if rng is None:
        age = 28
    else:
        if kind is None:
            kind = "daughter" if rng.random() < 0.5 else "wife"
        age = (rng.randint(16, 24) if kind == "daughter"
               else rng.randint(24, 35))
    o.spouse_age_at.append(age - month // 12)

class Officer:
    __slots__ = ("spouses", "spouse_children", "spouse_age_at",
                 "dues",
                 "has_daughter", "daughter_married",
                 "age", "trust", "charm", "private", "personal",
                 "prison_until", "prison_months", "merit", "might", "intel",
                 "grade", "rank_tier", "ahead", "competition")
    def __init__(self, rng, age=None, charm_mean=55):
        self.spouses = 0
        self.spouse_children = []
        self.spouse_age_at = []  # 배우자 나이 - 경과년(기준 나이)
        self.dues = []  # (출산 월, 배우자 index)
        self.has_daughter = rng.random() < 0.55
        self.daughter_married = False
        self.age = age if age is not None else rng.randint(20, 50)
        self.trust = max(15, min(95, rng.gauss(58, 12)))
        self.charm = max(5, min(100, rng.gauss(charm_mean, 15)))
        self.private = rng.randint(250, 700)
        self.personal = rng.randint(50, 300)
        self.prison_until = -1
        self.prison_months = 0
        self.merit = int(rng.expovariate(1 / 180)) if age is None else 0
        # 무관급=지력보다 무력이 상대적으로 높은 장수,
        # 문관급=그 반대. 약탈 자신감·전투 유불리에 씁니다.
        self.might = max(5, min(100, rng.gauss(58, 16)))
        self.intel = max(5, min(100, rng.gauss(55, 16)))
        self.grade = 0
        self.rank_tier = merit_tier(self.merit)
        self.ahead = 0
        self.competition = False

def children_of(o):
    return sum(o.spouse_children)

class Faction:
    __slots__ = ("officers", "cities", "treasury", "alive",
                 "initial_officers", "initial_cities", "raids",
                 "raid_wins", "spouses_from_raids", "commoner_raids",
                 "spouses_from_commoners", "born", "imprisonments",
                 "own_commoner_raids", "max_prisoners", "title_rank",
                 "daughter_marriages", "female_targets",
                 "family_present", "seize_wins",
                 "spouses_to_unmarried", "daughter_to_unmarried",
                 "other_spouses", "caravan_raids",
                 "raids_king", "raids_nonking",
                 "officer_months_king", "officer_months_nonking",
                 "matured", "neighbor_power", "terrain",
                 "fallen_month")
    def __init__(self, n, rng):
        # 소국에는 매력 낮은 장수가 많다고 가정
        charm_mean = 45 if n <= 16 else 58
        self.officers = [Officer(rng, charm_mean=charm_mean)
                         for _ in range(n)]
        self.cities = max(1, round(n / 3 + rng.uniform(-1, 1)))
        self.treasury = 800 + self.cities * 300
        self.alive = True
        self.initial_officers = n
        self.initial_cities = self.cities
        self.raids = self.raid_wins = 0
        self.spouses_from_raids = 0
        self.commoner_raids = 0
        self.spouses_from_commoners = 0
        self.daughter_marriages = 0
        self.female_targets = 0
        self.family_present = 0
        self.seize_wins = 0
        self.spouses_to_unmarried = 0
        self.daughter_to_unmarried = 0
        self.other_spouses = 0
        self.caravan_raids = 0
        self.raids_king = self.raids_nonking = 0
        self.officer_months_king = 0
        self.officer_months_nonking = 0
        self.born = self.matured = 0
        self.imprisonments = 0
        self.own_commoner_raids = 0
        self.max_prisoners = 0
        self.title_rank = 0  # 0 제후, 1 왕, 2 황제(근사)
        # 이웃 전력: 중앙값 장수 25명 규모 세력 근사
        nb_officers = max(6, rng.lognormvariate(math.log(25), 0.55))
        self.neighbor_power = (nb_officers / 3 * 2500 +
                               nb_officers * 180 +
                               nb_officers * 800 * 0.35)
        self.terrain = rng.uniform(0.75, 1.3)  # 험지일수록 방어 유리
        self.fallen_month = -1
    @property
    def weak(self):
        return self.initial_officers <= 16
    def avg_trust(self):
        return (statistics.mean(o.trust for o in self.officers)
                if self.officers else 60)
    def power(self):
        priv = sum(o.private for o in self.officers)
        return (self.cities * 2500 + len(self.officers) * 180 +
                priv * 0.35 + max(0, self.treasury) * 0.3)

def run(rng, years, commoners=True, old_ai=False):
    factions = [Faction(n, rng) for n in FACTION_SIZES]
    pending = []  # (mature_month, faction_index)
    snapshots = {}
    for month in range(years * 12 + 1):
        if month % 60 == 0:
            alive = [f for f in factions if f.alive]
            all_o = [o for f in alive for o in f.officers]
            weak_f = [f for f in factions if f.weak]
            weak_alive = [f for f in weak_f if f.alive]
            weak_o = [o for f in weak_alive for o in f.officers]
            large_o = [o for f in alive if not f.weak
                       for o in f.officers]
            snapshots[month // 12] = dict(
                officers=len(all_o),
                marriage=(sum(o.spouses > 0 for o in all_o) /
                          max(1, len(all_o))),
                weak_survival=len(weak_alive) / len(weak_f),
                weak_officers=(statistics.mean(
                    len(f.officers) for f in weak_alive)
                    if weak_alive else 0),
                weak_marriage=(sum(o.spouses > 0 for o in weak_o) /
                               max(1, len(weak_o))),
                weak_trust=(statistics.mean(o.trust for o in weak_o)
                            if weak_o else 0),
                weak_low_trust=(sum(o.trust < 35 for o in weak_o) /
                                max(1, len(weak_o))),
                large_trust=(statistics.mean(
                    o.trust for o in large_o) if large_o else 0),
                weak_raids_per_officer_year=(
                    sum(f.raids for f in weak_f) /
                    max(1, sum(f.initial_officers for f in weak_f)) /
                    max(1, month / 12)),
                large_raids_per_officer_year=(
                    sum(f.raids for f in factions if not f.weak) /
                    max(1, sum(f.initial_officers
                               for f in factions if not f.weak)) /
                    max(1, month / 12)),
                **{
                    f"{name}_{key}": value
                    for name, pred in (
                        ("king", lambda f: f.title_rank >= 1),
                        ("nonking", lambda f: f.title_rank < 1),
                    )
                    for group in [[f for f in alive if pred(f)]]
                    for key, value in (
                        ("factions", len(group)),
                        ("officers", statistics.mean(
                            len(f.officers) for f in group)
                            if group else 0),
                        ("initial", statistics.mean(
                            f.initial_officers for f in group)
                            if group else 0),
                        ("growth", statistics.mean(
                            len(f.officers) /
                            max(1, f.initial_officers)
                            for f in group) if group else 0),
                        ("cities", statistics.mean(
                            f.cities for f in group)
                            if group else 0),
                        ("spouses", statistics.mean(
                            o.spouses for f in group
                            for o in f.officers) if group else 0),
                        ("born", statistics.mean(
                            f.born for f in group) if group else 0),
                        ("matured", statistics.mean(
                            f.matured for f in group)
                            if group else 0),
                        ("trust", statistics.mean(
                            o.trust for f in group
                            for o in f.officers) if group else 0),
                        ("imprisonments", statistics.mean(
                            f.imprisonments for f in group)
                            if group else 0),
                        ("raids_per_officer_year", (
                            sum(f.raids_king if name == "king"
                                else f.raids_nonking
                                for f in factions) * 12 /
                            max(1, sum(
                                f.officer_months_king
                                if name == "king" else
                                f.officer_months_nonking
                                for f in factions)))),
                        ("graded_share", (
                            sum(o.grade > 0 for f in group
                                for o in f.officers) /
                            max(1, sum(len(f.officers)
                                       for f in group)))),
                        ("avg_salary", statistics.mean(
                            salary_of(f, o) for f in group
                            for o in f.officers) if group else 0),
                    )
                },
                weak_matured=statistics.mean(
                    f.matured for f in weak_f),
                weak_born=statistics.mean(f.born for f in weak_f),
                # 규모 구간 비교: 소국(초기 16명 이하),
                # 평범한 대국(35~60명), 알려진 대국(70명 이상).
                # 장수수는 생존 세력 평균, 출생/장성은 전체
                # 세력당 평균(멸망 세력 포함)이다.
                **{
                    f"{name}_{key}": value
                    for name, pred in (
                        ("small", lambda f: f.initial_officers <= 16),
                        ("ordinary", lambda f:
                            35 <= f.initial_officers <= 60),
                        ("known", lambda f:
                            f.initial_officers >= 70),
                    )
                    for group in [[f for f in factions if pred(f)]]
                    for alive_group in [[f for f in group if f.alive]]
                    for key, value in (
                        ("survival", len(alive_group) /
                            max(1, len(group))),
                        ("officers", statistics.mean(
                            len(f.officers) for f in alive_group)
                            if alive_group else 0),
                        ("born", statistics.mean(
                            f.born for f in group)),
                        ("matured", statistics.mean(
                            f.matured for f in group)),
                        ("daughter_marriages", statistics.mean(
                            f.daughter_marriages for f in group)),
                        ("spouses_per_officer", statistics.mean(
                            o.spouses for f in alive_group
                            for o in f.officers)
                            if alive_group else 0),
                        ("multi2", (sum(o.spouses >= 2
                            for f in alive_group
                            for o in f.officers) /
                            max(1, sum(len(f.officers)
                                       for f in alive_group)))),
                        ("multi3", (sum(o.spouses >= 3
                            for f in alive_group
                            for o in f.officers) /
                            max(1, sum(len(f.officers)
                                       for f in alive_group)))),
                        ("marriage_rate", (sum(o.spouses > 0
                            for f in alive_group
                            for o in f.officers) /
                            max(1, sum(len(f.officers)
                                       for f in alive_group)))),
                        ("commoner_spouses", statistics.mean(
                            f.spouses_from_commoners
                            for f in group)),
                        ("imprisonments", statistics.mean(
                            f.imprisonments for f in group)),
                        ("own_commoner_raids", statistics.mean(
                            f.own_commoner_raids for f in group)),
                        ("max_prisoners", statistics.mean(
                            f.max_prisoners for f in group)),
                        ("prisoner_share", statistics.mean(
                            sum(o.prison_until > month
                                for o in f.officers) /
                            max(1, len(f.officers))
                            for f in alive_group)
                            if alive_group else 0),
                        ("trust", statistics.mean(
                            o.trust for f in alive_group
                            for o in f.officers)
                            if alive_group else 0),
                    )
                },
            )
        if month == years * 12:
            break
        # 자녀 장성
        still = []
        for mature_month, fi in pending:
            if month >= mature_month and factions[fi].alive:
                factions[fi].officers.append(
                    Officer(rng, age=16 - month // 12))
                factions[fi].matured += 1
            elif month < mature_month:
                still.append((mature_month, fi))
        pending = still
        for fi, f in enumerate(factions):
            if not f.alive:
                continue
            n = len(f.officers)
            # 칭왕: 도시 4개 이상(주 2개 근사), AI 월 판정
            # 포화(장수>=도시*2)면 25%, 아니면 10%.
            # 칭제는 옥새 근사로 왕 중 월 2%만.
            if f.title_rank < 1 and f.cities >= 4 and \
                    rng.random() < (0.25 if n >= f.cities * 2
                                    else 0.10):
                f.title_rank = 1
            elif f.title_rank == 1 and rng.random() < 0.02:
                f.title_rank = 2
            # --- 약탈 행위 (행위 빈도만 세력 규모에 따라 다름) ---
            cap = (999 if CAP_MODE=='none' else
                   1 + scarcity_pressure(n) // 18 if CAP_MODE=='scarcity'
                   else min(4, 1 + n // 25))
            done = 0
            prisoners_now = sum(o.prison_until > month
                                for o in f.officers)
            f.max_prisoners = max(f.max_prisoners, prisoners_now)
            assign_grades(f)
            if f.title_rank >= 1:
                f.officer_months_king += n
            else:
                f.officer_months_nonking += n
            for o in f.officers:
                if o.prison_until > month:
                    o.prison_months += 1
                o.personal = min(400, o.personal +
                                 salary_of(f, o))  # 구품 녹봉
                o.merit += rng.randint(0, 4)  # 명령 공적 근사
            if not old_ai and prisoners_now >= max(1, n // 8):
                cap = 0  # 수감자 많으면 그 달 약탈 쉼
            order = list(f.officers)
            rng.shuffle(order)
            if UNMARRIED_FIRST:
                order.sort(key=lambda o: o.spouses > 0)
            for o in order:
                if done >= cap:
                    break
                if o.private < 250 or o.prison_until > month or \
                        not (18 <= o.age + month // 12 <= 60):
                    continue
                if rng.random() * 100 >= raid_action_chance(
                        o, f, n):
                    continue
                done += 1
                f.raids += 1
                if f.title_rank >= 1:
                    f.raids_king += 1
                else:
                    f.raids_nonking += 1
                # 도시 백성 약탈 선호도: 직급 낮고 돈 적은
                # 무장은 75%, 그 외는 조건별 20~55%.
                # 구방식은 전부 자국, 신방식은 적국/중립 우선,
                # 자국은 신뢰도<40·소지금>=50일 때 8%만.
                is_commoner = commoners and rng.random() * 100 < \
                    commoner_raid_preference(o)
                own_commoner = False
                if is_commoner:
                    f.commoner_raids += 1
                    if old_ai:
                        own_commoner = True
                        escort = rng.uniform(55, 120)
                        enemy_target = False
                    else:
                        r = rng.random()
                        if r < 0.35:
                            enemy_target = True
                        elif r < 0.92:
                            enemy_target = False  # 중립/평화
                        elif o.trust < 40 and o.personal >= 50:
                            own_commoner = True
                            enemy_target = False
                        else:
                            enemy_target = False
                        # 관청에서 먼 백성만: 순찰 6~45명
                        escort = rng.uniform(6, 45)
                    if own_commoner:
                        f.own_commoner_raids += 1
                    female = rng.random() < (0.85 if o.spouses == 0
                                             else MARRIED_FEMALE)
                else:
                    f.caravan_raids += 1
                    escort = rng.uniform(350, 850)
                    female = False
                    enemy_target = rng.random() < 0.35
                # 무력이 낮으면(문관급) 같은 사병이라도
                # 전투가 불리해 약탈 실패가 잦습니다.
                win_p = 1 / (1 + math.exp(
                    -(o.private * 1.6 - escort +
                      (o.might - 55) * 6) / 350))
                if rng.random() < win_p:
                    f.raid_wins += 1
                    loot = (rng.randint(30, 90) if is_commoner
                            else rng.randint(50, 160))
                    f.treasury += loot // 2
                    o.private = min(3000, o.private -
                                    int(escort * rng.uniform(0.05, 0.2)) +
                                    int(escort / 2))
                    if is_commoner:
                        # 여자 백성 본인이 처우 대상(35% 관문 없음)
                        if female:
                            f.female_targets += 1
                            if rng.random() * 100 < \
                                    family_seize_chance(o.trust,
                                                        o.charm):
                                f.seize_wins += 1
                                if o.spouses == 0:
                                    f.spouses_to_unmarried += 1
                                add_spouse(o, rng, month, "daughter")
                                f.spouses_from_raids += 1
                                f.spouses_from_commoners += 1
                    # 정해진 35% 가족 동행, 처우는 신뢰도 기반
                    elif rng.random() < (
                            FAMILY_TARGET_UNMARRIED
                            if o.spouses == 0
                            else FAMILY_TARGET_MARRIED):
                        # 처 없는 장수는 가족 동행 상단을 골라
                        # 노리고, 기혼자는 금·쌀 많은 행렬을
                        # 노려 가족 동행 비율이 낮습니다.
                        f.family_present += 1
                        if rng.random() * 100 < \
                                family_seize_chance(o.trust, o.charm) + \
                                (SEIZE_NEED if o.spouses == 0
                                 else -10 if o.spouses >= 2
                                 else 0):
                            f.seize_wins += 1
                            if o.spouses == 0 or rng.random() < 0.8:
                                if o.spouses == 0:
                                    f.spouses_to_unmarried += 1
                                add_spouse(o, rng, month)
                                f.spouses_from_raids += 1
                else:
                    o.private = max(0, o.private -
                                    int(o.private * rng.uniform(0.2, 0.5)))
                    if is_commoner and not old_ai:
                        # 소지금 몰수, 50 미만이면 감옥 구속
                        if o.personal < 50:
                            o.prison_until = month + \
                                (6 if enemy_target else 3)
                            f.imprisonments += 1
                        o.personal = 0
                if not enemy_target:
                    o.trust = max(0, o.trust - 8)
                    if f.officers:
                        f.officers[0].trust = max(
                            0, f.officers[0].trust - 5)
            # --- 기타 혼인 경로 (전 세력 동일 확률) ---
            if SIM_ONLY_PATHS and f.officers and rng.random() < 0.35:
                ruler = f.officers[0]
                if rng.random() < 0.30 and rng.random() * 100 < \
                        family_seize_chance(ruler.trust, ruler.charm):
                    add_spouse(ruler, rng, month)
                    f.other_spouses += 1
            for o in f.officers:
                if SIM_ONLY_PATHS and o.spouses == 0 and rng.random() < 0.0015:
                    add_spouse(o, rng, month)
                    f.other_spouses += 1
            # --- 같은 세력 안 성인 딸 혼인 주선 ---
            used_suitors = set()
            for father in list(f.officers):
                if (father.daughter_married or
                        not father.has_daughter or
                        father.age + month // 12 < 36 or
                        rng.random() >= 0.015):
                    continue
                suitors = [o for o in f.officers
                           if o is not father and
                           id(o) not in used_suitors and
                           16 <= o.age + month // 12 <= 55]
                if not suitors:
                    continue
                suitors.sort(key=lambda o: o.spouses if DAUGHTER_UNMARRIED_FIRST else 0)
                suitor = suitors[0]
                if rng.random() < 0.50:
                    if suitor.spouses == 0:
                        f.daughter_to_unmarried += 1
                    add_spouse(suitor, rng, month, "daughter")
                    father.daughter_married = True
                    f.daughter_marriages += 1
                    used_suitors.add(id(suitor))
            # --- 출산: 매달 시도, 월간 임신 확률 (전 세력 동일) ---
            for o in f.officers:
                still_due = []
                for due_month, idx in o.dues:
                    if due_month == month:
                        if children_of(o) < 3 and idx < len(
                                o.spouse_children):
                            # 쌍둥이 1.5%: 상한 한 명 초과 허용
                            twins = 2 if rng.random() < 0.015 else 1
                            o.spouse_children[idx] += twins
                            f.born += twins
                            for _ in range(twins):
                                pending.append((month + 16 * 12, fi))
                    else:
                        still_due.append((due_month, idx))
                o.dues = still_due
                if o.age + month // 12 > 55:
                    continue
                pregnant = {idx for _, idx in o.dues}
                for idx in range(min(o.spouses, 2)):
                    if (children_of(o) + len(o.dues) >= 3 or
                            o.spouse_children[idx] >= 2 or
                            idx in pregnant or
                            o.spouse_age_at[idx] + month // 12 > 40):
                        continue  # 여성 가임 기간 40세까지
                    chance = 0.012 if idx == 0 else 0.009
                    if rng.random() < chance:
                        o.dues.append((month + 9, idx))
            # --- 사병 자연 성장(녹봉 자동 모집 근사)·신뢰 회복 ---
            for o in f.officers:
                o.private = min(1274, o.private + 18)
                if month % 3 == 0 and o.trust < 70:
                    o.trust += 1
            # --- 수입/유지 ---
            f.treasury += f.cities * 110 - n * 14
            # --- 사망 (연초 근사) ---
            if month % 12 == 11:
                f.officers = [o for o in f.officers
                              if not (o.age + month // 12 > 55 and
                                      rng.random() <
                                      (o.age + month // 12 - 50) / 120)]
                if not f.officers:
                    f.alive = False
                    f.fallen_month = month
                    continue
            # --- 전쟁 멸망 위험 ---
            f.neighbor_power *= 1.003
            ratio = f.neighbor_power / max(1, f.power() * f.terrain)
            if ratio > 1.5:
                hazard = min(0.025, (ratio - 1.5) * 0.0035)
                # 동맹 보호: 국가 신뢰도 높을수록 위험 감소
                national = 60 + (f.officers[0].trust - 60) * 2 / 3
                hazard *= max(0.45, 1.15 - national / 160)
                if rng.random() < hazard:
                    f.alive = False
                    f.fallen_month = month
    return snapshots, factions

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--seeds", type=int, default=150)
    ap.add_argument("--years", type=int, default=30)
    ap.add_argument("--quick", action="store_true",
                    help="비교 실행 없이 본 실행만")
    ap.add_argument("--old-ai", action="store_true",
                    help="구방식 AI 약탈(자국 백성 40%)로 실행")
    ap.add_argument("--no-commoners", action="store_true",
                    help="도시 백성 약탈 없이 기존 규칙만 실행")
    args = ap.parse_args()
    runs = [run(random.Random(s), args.years,
                commoners=not args.no_commoners,
                old_ai=args.old_ai)
            for s in range(args.seeds)]
    if not args.quick and not args.old_ai and not args.no_commoners:
        old_runs = [run(random.Random(s), args.years,
                        commoners=True, old_ai=True)
                    for s in range(args.seeds)]
        print("\nAI 약탈 조정 비교 (같은 시드, 구방식 -> 신방식, "
              "30년 소국 세력당)")
        for k, label, fmt in (
                ("small_imprisonments", "구속 횟수", "{:.1f}"),
                ("small_own_commoner_raids", "자국 백성 약탈", "{:.1f}"),
                ("small_max_prisoners", "동시 수감 최대", "{:.2f}"),
                ("small_prisoner_share", "수감 장수 비율", "{:.3f}"),
                ("small_survival", "생존율", "{:.3f}"),
                ("small_officers", "장수수", "{:.1f}"),
                ("small_marriage_rate", "혼인률", "{:.3f}"),
                ("small_trust", "신뢰도", "{:.1f}")):
            y = min(30, args.years)
            ov = statistics.mean(r[0][y][k] for r in old_runs)
            nv = statistics.mean(r[0][y][k] for r in runs)
            print(f"  {label}: {fmt.format(ov)} -> {fmt.format(nv)}")
    base_runs = None
    if not args.quick and not args.no_commoners:
        base_runs = [run(random.Random(s), args.years,
                         commoners=False)
                     for s in range(args.seeds)]
    print(f"행위 기반 약탈 보상(확률 보너스 없음), {args.seeds}회 평균, "
          f"세력 {len(FACTION_SIZES)}개 시작 장수 {sum(FACTION_SIZES)}명")
    print("경과 전체혼인률 소국생존 소국장수(생존) 소국혼인률 "
          "소국신뢰도(<35비율) 대국신뢰도 약탈/장수·년(소국/대국) "
          "소국출생/장성(세력당)")
    for y in [0, 5, 10, 20, 30, 40]:
        if y > args.years:
            continue
        m = lambda k: statistics.mean(r[0][y][k] for r in runs)
        print(f"{y:>3}년 {m('marriage')*100:8.1f}% "
              f"{m('weak_survival')*100:7.1f}% "
              f"{m('weak_officers'):10.1f} "
              f"{m('weak_marriage')*100:9.1f}% "
              f"{m('weak_trust'):8.1f}({m('weak_low_trust')*100:.0f}%) "
              f"{m('large_trust'):9.1f} "
              f"{m('weak_raids_per_officer_year'):.2f}/"
              f"{m('large_raids_per_officer_year'):.2f} "
              f"{m('weak_born'):.1f}/{m('weak_matured'):.1f}")
    print("\n규모 구간 비교 (장수수=생존 세력 평균, "
          "출생/장성=전체 세력당 평균)")
    print("경과 소국 생존/장수/출생/장성/딸혼인 | "
          "평범한 대국 생존/장수/출생/장성/딸혼인 | "
          "알려진 대국 생존/장수/출생/장성/딸혼인")
    for y in [0, 5, 10, 20, 30, 40]:
        if y > args.years:
            continue
        m = lambda k: statistics.mean(r[0][y][k] for r in runs)
        cells = []
        for name in ("small", "ordinary", "known"):
            cells.append(
                f"{m(name + '_survival')*100:.1f}%/"
                f"{m(name + '_officers'):.1f}/"
                f"{m(name + '_born'):.1f}/"
                f"{m(name + '_matured'):.1f}/"
                f"{m(name + '_daughter_marriages'):.1f}")
        print(f"{y:>3}년 " + " | ".join(cells))
    print("\n칭왕 이상 vs 그 이하 (생존 세력, 장수 숫자)")
    print("경과 칭왕이상 세력수 장수(초기->현재, 배율) 도시 "
          "처/장수 출생/장성 신뢰도 구속 | "
          "그이하 세력수 장수(초기->현재, 배율) 도시 "
          "처/장수 출생/장성 신뢰도 구속")
    for y in [0, 10, 20, 30, 40]:
        if y > args.years:
            continue
        m = lambda k: statistics.mean(r[0][y][k] for r in runs)
        def cell(name):
            return (f"{m(name+'_factions'):.1f} "
                    f"{m(name+'_initial'):.1f}->"
                    f"{m(name+'_officers'):.1f}명"
                    f"({m(name+'_growth'):.2f}배) "
                    f"도시{m(name+'_cities'):.1f} "
                    f"처{m(name+'_spouses'):.2f} "
                    f"{m(name+'_born'):.1f}/{m(name+'_matured'):.1f} "
                    f"신뢰{m(name+'_trust'):.1f} "
                    f"약탈/장수년{m(name+'_raids_per_officer_year'):.2f} "
                    f"품계안{m(name+'_graded_share')*100:.0f}% "
                    f"평균녹봉{m(name+'_avg_salary'):.0f} "
                    f"구속{m(name+'_imprisonments'):.1f}")
        print(f"{y:>3}년 {cell('king')} | {cell('nonking')}")
    if base_runs is not None:
        print("\n도시 백성 약탈 효과 (같은 시드, 백성 약탈 없음 -> 있음)")
        print("경과 구간 생존 장수 처/장수 처2+ 처3+ 혼인률 "
              "출생/장성 백성처(세력당) 신뢰도")
        for y in [5, 10, 20, 30]:
            if y > args.years:
                continue
            for name, label in (("small", "소국"),
                                ("ordinary", "평범대국"),
                                ("known", "알려진대국")):
                def mm(rr, k):
                    return statistics.mean(r[0][y][k] for r in rr)
                def cell(k, fmt="{:.1f}", scale=1):
                    return (fmt.format(mm(base_runs, name + k) * scale)
                            + "->" +
                            fmt.format(mm(runs, name + k) * scale))
                print(f"{y:>3}년 {label} "
                      f"{cell('_survival', '{:.1f}', 100)}% "
                      f"{cell('_officers')} "
                      f"{cell('_spouses_per_officer', '{:.2f}')} "
                      f"{cell('_multi2', '{:.0f}', 100)}% "
                      f"{cell('_multi3', '{:.0f}', 100)}% "
                      f"{cell('_marriage_rate', '{:.0f}', 100)}% "
                      f"{cell('_born')}/{cell('_matured')} "
                      f"{mm(runs, name + '_commoner_spouses'):.1f} "
                      f"{cell('_trust')}")
    # 혼인 경로 분해: 초기 장수 100명당 누적(전 세력 포함)
    print("\n혼인 경로 분해 (초기 장수 100명당 누적, "
          f"{args.years}년)")
    print("구간 약탈 승리 백성/행렬 여자표적 가족동행 처우성공 "
          "약탈배우자(미혼행) 딸혼인(미혼행) 기타")
    for label, pred in (("소국", lambda f: f.initial_officers <= 16),
                        ("평범대국", lambda f: 35 <= f.initial_officers <= 60),
                        ("알려진대국", lambda f: f.initial_officers >= 70)):
        group = [f for _, fs in runs for f in fs if pred(f)]
        base = sum(f.initial_officers for f in group) / 100
        per = lambda attr: sum(getattr(f, attr) for f in group) / base
        print(f"{label} {per('raids'):.0f} {per('raid_wins'):.0f} "
              f"{per('commoner_raids'):.0f}/{per('caravan_raids'):.0f} "
              f"{per('female_targets'):.0f} {per('family_present'):.0f} "
              f"{per('seize_wins'):.0f} "
              f"{per('spouses_from_raids'):.0f}"
              f"({per('spouses_to_unmarried'):.0f}) "
              f"{per('daughter_marriages'):.0f}"
              f"({per('daughter_to_unmarried'):.0f}) "
              f"{per('other_spouses'):.0f}")
    # 문관급(지력>무력) vs 무관급(무력>지력) 혼인·출산
    print("\n문관급 vs 무관급 (생존 세력 장수, "
          f"{args.years}년 시점)")
    print("구분 장수수 혼인률 처/장수 자녀/장수")
    for label, pred in (
            ("무관급 전체", lambda o, f: o.might > o.intel),
            ("문관급 전체", lambda o, f: o.might <= o.intel),
            ("무관급 소국", lambda o, f: o.might > o.intel
             and f.initial_officers <= 16),
            ("문관급 소국", lambda o, f: o.might <= o.intel
             and f.initial_officers <= 16),
            ("무관급 대국", lambda o, f: o.might > o.intel
             and f.initial_officers > 16),
            ("문관급 대국", lambda o, f: o.might <= o.intel
             and f.initial_officers > 16)):
        group = [o for _, fs in runs for f in fs if f.alive
                 for o in f.officers if pred(o, f)]
        if group:
            print(f"{label} {len(group)} "
                  f"{sum(o.spouses>0 for o in group)/len(group)*100:.1f}% "
                  f"{statistics.mean(o.spouses for o in group):.2f} "
                  f"{statistics.mean(children_of(o) for o in group):.2f}")
    # 소국 생존 조건 분석
    weak_all = [f for _, fs in runs for f in fs if f.weak]
    survived = [f for f in weak_all if f.alive]
    fallen = [f for f in weak_all if not f.alive]
    print(f"\n소국(초기 장수 16명 이하) {len(weak_all)}개 중 "
          f"{args.years}년 생존 {len(survived)/len(weak_all)*100:.1f}%")
    def avg(fs, fn):
        return statistics.mean(fn(f) for f in fs) if fs else 0
    print("생존 소국 평균: 초기장수 "
          f"{avg(survived, lambda f: f.initial_officers):.1f}, "
          f"초기도시 {avg(survived, lambda f: f.initial_cities):.1f}, "
          f"지형 {avg(survived, lambda f: f.terrain):.2f}, "
          f"약탈 {avg(survived, lambda f: f.raids):.0f}회, "
          f"약탈배우자 {avg(survived, lambda f: f.spouses_from_raids):.1f}, "
          f"장성자녀 {avg(survived, lambda f: f.matured):.1f}")
    print("멸망 소국 평균: 초기장수 "
          f"{avg(fallen, lambda f: f.initial_officers):.1f}, "
          f"초기도시 {avg(fallen, lambda f: f.initial_cities):.1f}, "
          f"지형 {avg(fallen, lambda f: f.terrain):.2f}, "
          f"약탈 {avg(fallen, lambda f: f.raids):.0f}회, "
          f"멸망시점 {avg(fallen, lambda f: f.fallen_month/12):.1f}년")
    for label, pred in [
            ("초기장수 8명 이하", lambda f: f.initial_officers <= 8),
            ("초기장수 9~12명", lambda f: 9 <= f.initial_officers <= 12),
            ("초기장수 13~16명", lambda f: 13 <= f.initial_officers <= 16),
            ("초기도시 1곳", lambda f: f.initial_cities <= 1),
            ("초기도시 2곳", lambda f: f.initial_cities == 2),
            ("초기도시 3곳 이상", lambda f: f.initial_cities >= 3),
            ("험지(지형 1.1 이상)", lambda f: f.terrain >= 1.1),
            ("평지(지형 0.9 미만)", lambda f: f.terrain < 0.9)]:
        group = [f for f in weak_all if pred(f)]
        if group:
            print(f"  {label}: 생존율 "
                  f"{sum(f.alive for f in group)/len(group)*100:.1f}% "
                  f"(n={len(group)})")

if __name__ == "__main__":
    main()
