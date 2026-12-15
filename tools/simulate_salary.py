#!/usr/bin/env python3
"""녹봉/사병/책 자산 인플레이션 시뮬레이션.

규칙 (EconomyUnits.SalaryOf / OfficerLife.AutoSpendPersonalGold):
- 녹봉 = 12 + 계급단계*10 + 직책(군주30/군사20/모사12), 매월 개인돈.
- 개인돈 예비금(AI 80, 플레이어 200) 초과분의 80%(플레이어 60%)를
  무관(무력/통솔 우세)은 사병(1당 3명, 상한 min(10000,1000+계급*1200+통솔*40),
  자동 모집은 녹봉 70%로 유지 가능한 규모까지),
  문관(지력/정치 우세)은 책(25+권수*10, 상한 40권)에 자동 지출.
- 사병 유지비 월 ceil(명/200+(명/1000)^2) 누진(1천6/3천24/5천50/1만150),
  못 내면 부족분 비례 15~50% 이탈. 체력은 일반병 2배.
- 책 보너스 = min(10, round(sqrt(권수)*1.5)), 직접 미니게임 전용.
전 장수 1,094명, 계급 분포 가정(0:60% 1:20% 2:10% 3:6% 4:3% 5:1%),
10년(120개월) + 포상 등 월평균 +5 가정.
"""
import json, math, random, statistics
from pathlib import Path

rng = random.Random(42)
data = json.loads((Path(__file__).parent.parent /
    "Assets/Data/officers.json").read_text())
officers = data["officers"] if isinstance(data, dict) else data

def tier():
    r = rng.random()
    return 0 if r < .60 else 1 if r < .80 else 2 if r < .90 else \
        3 if r < .96 else 4 if r < .99 else 5

def run(months=120, player=False):
    reserve = 200 if player else 80
    rate = 0.60 if player else 0.80
    results = []
    for o in officers:
        st = o["stats"]; t = tier()
        salary = 12 + t * 10
        gold, troops, books = 100, 0, 0
        cap = min(10000, 1000 + t * 1200 + st["leadership"] * 40)
        martial = max(st["might"], st["leadership"])
        civil = max(st["intelligence"], st["politics"])
        lean = martial - civil
        for _ in range(months):
            gold += salary + 5  # 포상/보너스 월평균 가정
            upkeep = math.ceil(troops/200 + (troops/1000)**2) if troops else 0
            if upkeep:
                if gold >= upkeep: gold -= upkeep
                else:
                    shortfall = (upkeep-gold)/upkeep
                    gold = 0
                    troops -= max(10, math.ceil(troops*min(.5,.15+shortfall*.35)))
            excess = gold - reserve
            if excess <= 0: continue
            budget = int(excess * rate)
            troop_b = budget if lean > 5 else 0 if lean < -5 else budget // 2
            book_b = budget - troop_b
            if troop_b:
                # 자동 모집은 녹봉 70% 유지 가능 규모까지
                lo, hi = 0, cap
                while lo < hi:
                    mid = (lo+hi+1)//2
                    if math.ceil(mid/200+(mid/1000)**2) <= salary*0.7: lo = mid
                    else: hi = mid-1
                sustain = lo
                gain = min(min(cap, sustain) - troops, troop_b * 3)
                if gain > 0:
                    cost = (gain + 2) // 3
                    gold -= cost; troops += gain
                else:
                    book_b += troop_b
            while book_b > 0 and books < 40:
                cost = 25 + books * 10
                if cost > book_b: break
                gold -= cost; books += 1; book_b -= cost
        bonus = min(10, round(math.sqrt(books) * 1.5)) if books else 0
        results.append((gold, troops, books, bonus, lean))
    return results

for label, player in [("AI 장수", False), ("플레이어 장수", True)]:
    r = run(player=player)
    golds = [x[0] for x in r]
    martial = [x for x in r if x[4] > 5]
    civil = [x for x in r if x[4] < -5]
    print(f"[{label}] 10년 후 개인돈 평균 {statistics.mean(golds):.0f} "
          f"중앙값 {statistics.median(golds):.0f} 최대 {max(golds)}")
    print(f"  무관 {len(martial)}명 사병 평균 "
          f"{statistics.mean([x[1] for x in martial]):.0f}명")
    print(f"  문관 {len(civil)}명 책 평균 "
          f"{statistics.mean([x[2] for x in civil]):.1f}권 "
          f"책보너스 평균 {statistics.mean([x[3] for x in civil]):.1f}")
    # 무지출 비교: 녹봉만 쌓이면
    print(f"  (자동지출 없으면 개인돈 평균 약 "
          f"{100 + (12 + 8 + 5) * 120} 수준으로 인플레이션)")


print("\n[유지 가능 규모] 녹봉별 (유지비<=녹봉70% / 녹봉 전액)")
for label, salary in [("일반 tier0",12),("tier2",32),("tier3",42),("tier5",62),("군주 tier5",92),("군사 tier5",82)]:
    def sustain(budget):
        lo,hi=0,10000
        while lo<hi:
            mid=(lo+hi+1)//2
            if math.ceil(mid/200+(mid/1000)**2)<=budget: lo=mid
            else: hi=mid-1
        return lo
    print(f"  {label} 녹봉{salary}: {sustain(salary*0.7)}명 / {sustain(salary)}명, "
          f"1만명 유지비 {math.ceil(10000/200+100)}/월")
