#!/usr/bin/env python3
"""ThreeDragons 군주 목표 AI 시뮬레이션 (기존 AI vs 목표 AI).

목표 판정(GameState.RulerGoalOf와 동일):
- 칭왕(TitleRank>=1) 이후: 황제 목표, 주변국 도시 정복 집중
- 장수 <=12 또는 장수 < 도시*2: 장수 늘리기 우선 (수색·등용
  자주, 포로 회유, 회유 장수·저충성 장수 포상 자주)
- 장수 >= 도시*3 이면서 20명 이상: 영토 확장 (빈땅·타국 도시,
  공격 문턱 하락)
- 중간 구간: 부족 압박 18 이상이면 장수 확보, 아니면 확장

기존 AI 근사: 등용 월 30% 1회 무작위, 포상 충성<45 최대 2명,
포로 석방 매력 기반·회유 보너스 없음, 공격 문턱 고정.
목표 AI 근사: 등용 월 80% 최대 2회 후보 선택, 포상 문턱
장수목표 55/회유장수 75 최대 4명, 포로 석방 1/4·회유 포상
비용으로 성공률 +12%p, 공격 문턱 목표별 조정.

전쟁·멸망은 이웃 전력 대비 월간 위험으로 근사하고, 도시 점령은
포화·황제 목표에서 전력 우세 시 확률로 일어납니다. 자녀·혼인은
이 비교에서 제외합니다(양쪽 동일 조건이라 차이 요인 아님).

사용법: python3 tools/simulate_ruler_goals.py [--seeds 150] [--years 30]
"""
import argparse, math, random, statistics

FACTION_SIZES = [90, 70, 60, 55, 50, 45, 40, 35, 30, 25, 20, 15, 10, 8]

def scarcity(officers):
    if officers <= 0: return 0
    return (30 if officers <= 6 else 24 if officers <= 10 else
            18 if officers <= 16 else 12 if officers <= 25 else
            6 if officers <= 40 else 0)

class Officer:
    __slots__ = ("loyalty", "age", "prisoner_month", "charm")
    def __init__(self, rng, loyalty=70, prisoner_month=-999):
        self.loyalty = loyalty
        self.age = rng.randint(20, 50)
        self.prisoner_month = prisoner_month
        self.charm = max(5, min(100, rng.gauss(55, 15)))

class Faction:
    __slots__ = ("officers", "cities", "gold", "alive", "title",
                 "initial_officers", "initial_cities",
                 "neighbor_power", "terrain", "fallen_month",
                 "recruited", "prisoner_joined", "rewards", "goal_months")
    def __init__(self, n, rng):
        self.officers = [Officer(rng, loyalty=rng.randint(55, 85))
                         for _ in range(n)]
        self.cities = max(1, round(n / 3 + rng.uniform(-1, 1)))
        self.gold = 800 + self.cities * 300
        self.alive = True
        self.title = 0
        self.initial_officers = n
        self.initial_cities = self.cities
        nb = max(6, rng.lognormvariate(math.log(25), 0.55))
        self.neighbor_power = nb / 3 * 2500 + nb * 180
        self.terrain = rng.uniform(0.75, 1.3)
        self.fallen_month = -1
        self.recruited = self.prisoner_joined = self.rewards = 0
        self.goal_months = [0, 0, 0]  # recruit/expand/imperial
    def goal(self):
        if self.title >= 1:
            return 2
        n, c = len(self.officers), max(1, self.cities)
        if n <= 12 or n < c * 2:
            return 0
        if n >= c * 3 and n >= 20:
            return 1
        return 0 if scarcity(n) >= 12 else 1
    def power(self):
        return (self.cities * 2500 + len(self.officers) * 180 +
                max(0, self.gold) * 0.3)

def run(seed, years, goal_ai):
    rng = random.Random(seed * 7919)  # paired seeds
    init_rng = random.Random(seed)
    factions = [Faction(n, init_rng) for n in FACTION_SIZES]
    free_pool = 260  # 재야 장수 풀 (공유, 유한)
    snapshots = {}
    for month in range(years * 12 + 1):
        if month % 60 == 0:
            snap = {}
            for name, pred in (("small", lambda f: f.initial_officers <= 16),
                               ("ordinary", lambda f: 35 <= f.initial_officers <= 60),
                               ("known", lambda f: f.initial_officers >= 70),
                               ("all", lambda f: True)):
                group = [f for f in factions if pred(f)]
                alive = [f for f in group if f.alive]
                snap[name + "_survival"] = len(alive) / max(1, len(group))
                snap[name + "_officers"] = (statistics.mean(
                    len(f.officers) for f in alive) if alive else 0)
                snap[name + "_cities"] = (statistics.mean(
                    f.cities for f in alive) if alive else 0)
            snapshots[month // 12] = snap
        if month == years * 12:
            break
        order = list(factions)
        rng.shuffle(order)
        for f in order:
            if not f.alive:
                continue
            goal = f.goal() if goal_ai else 1
            if goal_ai:
                f.goal_months[goal] += 1
            n = len(f.officers)
            # 수입/유지
            f.gold += f.cities * 110 - n * 14
            # --- 포상 유지 ---
            if goal_ai:
                threshold = 55 if goal == 0 else 55 if goal == 2 else 45
                max_rewards = 4 if goal == 0 else 3 if goal == 2 else 2
                reserve = 400 if goal == 0 else 1000
            else:
                threshold, max_rewards, reserve = 45, 2, 1000
            cands = [o for o in f.officers[1:]
                     if o.loyalty < threshold or
                     (goal_ai and month - o.prisoner_month <= 24
                      and o.loyalty < 75)]
            cands.sort(key=lambda o: (
                0 if month - o.prisoner_month <= 24 else 1, o.loyalty))
            done = 0
            for o in cands:
                if done >= max_rewards or f.gold <= reserve:
                    break
                f.gold -= 200
                o.loyalty = min(100, o.loyalty + 12)
                f.rewards += 1
                done += 1
            # --- 재야 등용 ---
            if goal_ai:
                chance = 0.80 if goal == 0 else 0.40 if goal == 2 else 0.15
                attempts = 2 if goal == 0 else 1
                reserve = 500 if goal == 0 else 1500
                success = 0.50  # 후보 선택
            else:
                chance, attempts, reserve, success = 0.30, 1, 1500, 0.40
            for _ in range(attempts):
                if f.gold <= reserve or free_pool <= 0:
                    break
                if rng.random() >= chance:
                    break
                cost = rng.randint(400, 650)  # RecruitCost 근사
                if f.gold < cost:
                    break
                f.gold -= cost
                if rng.random() < success:
                    free_pool -= 1
                    f.officers.append(Officer(rng, loyalty=60))
                    f.recruited += 1
            # --- 포로 회유 (전쟁·국경에서 포로 발생 근사) ---
            prisoner_p = 0.06 + min(0.10, f.cities * 0.004)
            if rng.random() < prisoner_p:
                ruler_charm = f.officers[0].charm if f.officers else 50
                release = max(0, min(30, 2 + round((ruler_charm - 50) / 2)))
                if goal_ai and goal == 0:
                    release //= 4
                if rng.random() * 100 >= release:
                    recruit_chance = 0.35
                    loyalty = 45
                    if goal_ai and goal == 0 and f.gold >= 500:
                        f.gold -= 200  # 회유 포상 비용
                        recruit_chance += 0.12
                        loyalty = 52
                    if rng.random() < recruit_chance:
                        f.officers.append(Officer(
                            rng, loyalty=loyalty,
                            prisoner_month=month))
                        f.prisoner_joined += 1
            # --- 확장/정복 ---
            # 공격 문턱: 장수목표는 신중, 확장·황제는 적극적
            if goal_ai:
                aggression = (0.35 if goal == 0 else
                              1.35 if goal == 2 else 1.15)
            else:
                aggression = 1.0
            ratio = f.power() * f.terrain / max(1, f.neighbor_power)
            capture_p = 0.012 * aggression * max(0.2, min(1.6, ratio))
            if rng.random() < capture_p:
                f.cities += 1
                f.gold -= 150
                # 점령지 수비 장수 일부 포로 회유 기회
                if rng.random() < 0.25:
                    f.officers.append(Officer(
                        rng, loyalty=50, prisoner_month=month))
                    f.prisoner_joined += 1
            # --- 칭왕/칭제 ---
            if f.title == 0 and f.cities >= 6:  # 군현 2곳 근사
                saturated = len(f.officers) >= f.cities * 2
                p = 0.25 if (goal_ai and saturated) else 0.10
                if rng.random() < p:
                    f.title = 1
                    for o in f.officers:
                        o.loyalty = min(100, o.loyalty + 5)
            elif f.title == 1 and f.cities >= 10:
                p = 0.35 if goal_ai else 0.20
                if rng.random() < p:
                    f.title = 2
                    for o in f.officers:
                        o.loyalty = min(100, o.loyalty + 8)
            # --- 충성 변동·이반·사망 ---
            survivors = []
            for i, o in enumerate(f.officers):
                if o.loyalty < 70:
                    o.loyalty += 1
                elif o.loyalty > 90:
                    o.loyalty -= 1
                if i > 0 and o.loyalty < 35 and \
                        rng.random() < (35 - o.loyalty) / 100:
                    continue  # 이반
                age = o.age + month // 12
                if month % 12 == 11 and age > 55 and \
                        rng.random() < (age - 50) / 120:
                    continue  # 사망
                survivors.append(o)
            f.officers = survivors
            if not f.officers:
                f.alive = False
                f.fallen_month = month
                continue
            # --- 멸망 위험 ---
            f.neighbor_power *= 1.003
            ratio = f.neighbor_power / max(1, f.power() * f.terrain)
            if ratio > 1.5:
                hazard = min(0.025, (ratio - 1.5) * 0.0035)
                if rng.random() < hazard:
                    f.alive = False
                    f.fallen_month = month
    return snapshots, factions

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--seeds", type=int, default=150)
    ap.add_argument("--years", type=int, default=30)
    args = ap.parse_args()
    base = [run(s, args.years, False) for s in range(args.seeds)]
    goal = [run(s, args.years, True) for s in range(args.seeds)]
    print(f"군주 목표 AI 비교, {args.seeds}회 평균, 세력 "
          f"{len(FACTION_SIZES)}개 (장수수·도시는 생존 세력 평균)")
    for name, label in (("small", "소국(초기 장수 16 이하)"),
                        ("ordinary", "평범한 대국(35~60)"),
                        ("known", "알려진 대국(70 이상)")):
        print(f"\n[{label}] 경과: 생존율 기존→목표 / 장수 기존→목표 "
              f"/ 도시 기존→목표")
        for y in (0, 5, 10, 20, 30):
            if y > args.years:
                continue
            mb = lambda k: statistics.mean(r[0][y][name + k] for r in base)
            mg = lambda k: statistics.mean(r[0][y][name + k] for r in goal)
            print(f"{y:>3}년 {mb('_survival')*100:5.1f}%→"
                  f"{mg('_survival')*100:5.1f}% / "
                  f"{mb('_officers'):5.1f}→{mg('_officers'):5.1f} / "
                  f"{mb('_cities'):5.1f}→{mg('_cities'):5.1f}")
    for label, runs in (("기존", base), ("목표", goal)):
        small = [f for _, fs in runs for f in fs
                 if f.initial_officers <= 16]
        print(f"{label} 소국 누적(세력당): 등용 "
              f"{statistics.mean(f.recruited for f in small):.1f}, "
              f"포로회유 합류 "
              f"{statistics.mean(f.prisoner_joined for f in small):.1f}, "
              f"포상 {statistics.mean(f.rewards for f in small):.0f}회")
    small_goal = [f for _, fs in goal for f in fs
                  if f.initial_officers <= 16]
    total = sum(sum(f.goal_months) for f in small_goal) or 1
    print("목표 AI 소국 목표 비중: 장수확보 "
          f"{sum(f.goal_months[0] for f in small_goal)/total*100:.0f}%, "
          "확장 "
          f"{sum(f.goal_months[1] for f in small_goal)/total*100:.0f}%, "
          "황제 "
          f"{sum(f.goal_months[2] for f in small_goal)/total*100:.0f}%")

if __name__ == "__main__":
    main()
