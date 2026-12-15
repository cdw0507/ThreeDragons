#!/usr/bin/env python3
"""ThreeDragons 혼인/자녀 밸런스 시뮬레이션 (약소 보정+출산 제한).

새 규칙 근사:
- 약소 세력 혼인 보정: 소속 장수 6명 이하 +30%p, 10명 이하 +24,
  16명 이하 +18, 25명 이하 +12, 40명 이하 +6. 배우자 1명이면
  절반, 2명 이상이면 0 (처첩 축적에는 보정 없음).
- 경로: 포로 가문 이벤트(발생 30%+보정, 강탈 선택 신뢰도 기반
  평균 25%+보정), 도박 담보/행렬 약탈(미혼 무장 월 소확률,
  보정 비례), 약소 AI 세력 주점 만남 혼인(세력당 월 보정/2 %).
  녹봉(돈)으로 아내를 사는 경로는 없음.
- 출산 제한: 시도 간격 12개월, 배우자당 2명, 장수당 총 3명.
  AI 시도 월 1.0%(약소 보정 12 이상이면 2.0%), 성공 45%, 9개월 뒤
  출산, 15세에 장성해 신무장 장수로 아버지 세력 합류.
- 자녀 신무장은 가상 초상화 풀(남/여 각 20종)에서 가장 적게
  쓰인 얼굴을 배정받고 이름 풀 134종 조합을 씀.

사용법: python3 tools/simulate_marriage.py [--seeds 300] [--years 30]
"""
import argparse, random, statistics

FACTION_SIZES = [90, 70, 60, 55, 50, 45, 40, 35, 30, 25, 20, 15, 10, 8]

def weak_bonus(officers, spouses):
    if spouses >= 2:
        return 0
    b = (30 if officers <= 6 else 24 if officers <= 10 else
         18 if officers <= 16 else 12 if officers <= 25 else
         6 if officers <= 40 else 0)
    return b // 2 if spouses == 1 else b

class Officer:
    __slots__ = ("faction", "spouses", "children", "last_attempt",
                 "due", "age")
    def __init__(self, faction, rng):
        self.faction = faction
        self.spouses = 0
        self.children = 0
        self.last_attempt = -999
        self.due = -1
        self.age = rng.randint(20, 50)

def run(rng, years):
    factions = [[Officer(i, rng) for _ in range(n)]
                for i, n in enumerate(FACTION_SIZES)]
    pending_children = []
    born = matured = 0
    snapshots = {}
    for month in range(years * 12 + 1):
        if month % 60 == 0:
            all_o = [o for f in factions for o in f]
            married = sum(1 for o in all_o if o.spouses > 0)
            weak = [o for f in factions if len(f) <= 16 for o in f]
            weak_married = sum(1 for o in weak if o.spouses > 0)
            snapshots[month // 12] = (
                len(all_o), married, married / max(1, len(all_o)),
                len(weak), weak_married / max(1, len(weak)),
                born, matured)
        if month == years * 12:
            break
        still = []
        for mature_month, fi in pending_children:
            if month >= mature_month:
                factions[fi].append(Officer(fi, rng))
                factions[fi][-1].age = 15
                matured += 1
            else:
                still.append((mature_month, fi))
        pending_children = still
        for fi, members in enumerate(factions):
            size = len(members)
            unmarried = [o for o in members if o.spouses == 0
                         and 20 <= o.age + month // 12 <= 45]
            if unmarried:
                bonus = weak_bonus(size, 0)
                if bonus > 0 and rng.random() * 100 < bonus / 2:
                    rng.choice(unmarried).spouses = 1
            if rng.random() < 0.35:
                ruler = members[0]
                bonus = weak_bonus(size, ruler.spouses)
                if (rng.random() * 100 < 30 + bonus and
                        rng.random() * 100 < 25 + bonus):
                    ruler.spouses += 1
            for o in unmarried:
                if o.spouses > 0:
                    continue
                bonus = weak_bonus(size, 0)
                if rng.random() * 100 < 0.15 + bonus * 0.02:
                    o.spouses = 1
            for o in members:
                if o.due == month:
                    o.due = -1
                    if o.children < 3:
                        o.children += 1
                        born += 1
                        pending_children.append(
                            (month + 15 * 12, fi))
                if (o.spouses > 0 and o.children < 3 and
                        o.due < 0 and
                        month - o.last_attempt >= 12 and
                        o.age + month // 12 <= 55):
                    chance = 2.0 if weak_bonus(size, 0) >= 12 else 1.0
                    if rng.random() * 100 < chance:
                        o.last_attempt = month
                        if rng.random() < 0.45:
                            o.due = month + 9
    return snapshots

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--seeds", type=int, default=300)
    ap.add_argument("--years", type=int, default=30)
    args = ap.parse_args()
    runs = [run(random.Random(s), args.years)
            for s in range(args.seeds)]
    print(f"약소 보정+출산 제한, {args.seeds}회 평균, "
          f"세력 {len(FACTION_SIZES)}개 시작 장수 "
          f"{sum(FACTION_SIZES)}명")
    print("경과  전체장수  혼인장수  혼인률  약소장수  약소혼인률  "
          "출생자녀  장성장수")
    for y in [0, 5, 10, 20, 30]:
        if y > args.years:
            continue
        vals = [statistics.mean(r[y][i] for r in runs)
                for i in range(7)]
        print(f"{y:>3}년 {vals[0]:8.0f} {vals[1]:9.1f} "
              f"{vals[2]*100:6.1f}% {vals[3]:8.0f} "
              f"{vals[4]*100:9.1f}% {vals[5]:9.1f} {vals[6]:9.1f}")

if __name__ == "__main__":
    main()
