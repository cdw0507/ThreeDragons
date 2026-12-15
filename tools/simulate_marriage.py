#!/usr/bin/env python3
"""ThreeDragons 혼인률 시뮬레이션.

현재 게임 구조를 근사한다.
- 시작 시 배우자 기록 없음(OfficerSpouses 빈 목록) -> 혼인률 0%에서 시작
- 여성 장수는 22명뿐이라 여성 장수와의 혼인은 전체 혼인률에 거의 기여 못 함
- AI 혼인 생성 경로는 사실상 포로/세력 멸망 가문 이벤트뿐이고
  받는 쪽은 세력 군주(holder=RulerOf)라 혼인이 군주에게 집중됨
  (이벤트 확률 포로 30%·멸망 70%, AI가 정실/측실로 맞이할 확률은
   신뢰도 기반 강탈 확률 평균 약 25% 중 혼인 선택 약 80%)
- 하녀/측실 혼인 제안은 배우자를 옮길 뿐 혼인 장수 수를 늘리지 않음
- 플레이어가 적극 개입하면 도박 담보·포로 처우·외교 혼인·친밀도
  제안으로 본인과 부하 혼인을 늘릴 수 있음(적극 플레이 시나리오)

사용법: python3 tools/simulate_marriage.py [--seeds 200] [--years 20]
"""
import argparse, json, os, random, statistics

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
FEMALE = {
    "da_qiao","xiao_qiao","diao_chan","zhen_ji","cai_yan","zhu_rong",
    "bian_furen","wang_yi","xin_xianying","zhang_chunhua","ma_yunlu",
    "sun_luban","wang_yuanji","yang_huiyu","cao_jie","empress_zhang_2",
    "jia_nanfeng","lady_sun","deng_mengnu","lady_sun_6","lady_he_2",
    "queen_himiko",
}

def alive(o, year):
    return (o.get("birth") or 0) <= year - 15 and (o.get("death") or 999) >= year

def run(rng, officers, years, player_active):
    start = 190
    # holder -> [primary_count, secondary_count]
    spouses = {}
    female_married = set()
    snapshots = {}
    rulers = 14  # 190년 세력 수 근사, 시간 지나며 감소
    for month in range(years * 12 + 1):
        year = start + month / 12
        if month % 12 == 0:
            pool = [o for o in officers if alive(o, int(year))]
            # holder는 군주/플레이어측 장수 슬롯으로 근사하므로
            # 배우자 기록이 있는 슬롯 수를 혼인 장수 수로 센다
            married = [oid for oid, v in spouses.items()
                       if v[0] + v[1] > 0]
            prim = sum(1 for oid in married if spouses[oid][0] > 0)
            snapshots[int(year) - start] = (
                len(pool), len(married), prim, len(female_married))
        if month == years * 12:
            break
        # 전쟁 포로 가문 이벤트: 초반 잦고 후반 감소 (월 기대 횟수)
        lam = max(0.15, 0.9 - month / 240 * 0.6)
        events = 0
        x = rng.random()
        # 포아송 근사 (lam<1)
        if x < lam * 0.75: events = 1
        if x < lam * 0.18: events = 2
        for _ in range(events):
            if rng.random() >= 0.30:  # 이벤트 발생 확률
                continue
            if rng.random() >= 0.25 * 0.80:  # 강탈 선택 중 혼인
                continue
            holder = f"ruler_{rng.randrange(max(4, rulers - month // 60))}"
            cur = spouses.setdefault(holder, [0, 0])
            if cur[0] == 0 and rng.random() < 0.45:
                cur[0] = 1
            else:
                cur[1] += 1
        # 세력 멸망 가문 이벤트 (연 0.3회 근사)
        if rng.random() < 0.025 and rng.random() < 0.70 * 0.25 * 0.80:
            holder = f"ruler_{rng.randrange(max(4, rulers - month // 60))}"
            cur = spouses.setdefault(holder, [0, 0])
            if cur[0] == 0: cur[0] = 1
            else: cur[1] += 1
        # 여성 장수 혼인 (외교 조건/포로 등, 드묾)
        if rng.random() < 0.01:
            cand = [f for f in FEMALE if f not in female_married]
            if cand:
                female_married.add(rng.choice(cand))
        if player_active:
            # 플레이어 본인+부하: 도박 담보/포로/친밀도 제안으로
            # 월 6% 확률로 한 명 혼인 (이미 혼인한 장수는 측실 추가)
            if rng.random() < 0.06:
                holder = f"player_side_{rng.randrange(30)}"
                cur = spouses.setdefault(holder, [0, 0])
                if cur[0] == 0: cur[0] = 1
                else: cur[1] += 1
    return snapshots

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--seeds", type=int, default=200)
    ap.add_argument("--years", type=int, default=20)
    args = ap.parse_args()
    officers = json.load(open(os.path.join(
        ROOT, "Assets/Data/officers.json")))["officers"]
    print(f"전체 장수 {len(officers)}명, 여성 장수 "
          f"{sum(1 for o in officers if o['id'] in FEMALE)}명")
    for label, active in [("AI만 (플레이어 개입 없음)", False),
                          ("플레이어 적극 개입", True)]:
        runs = [run(random.Random(s), officers, args.years, active)
                for s in range(args.seeds)]
        print(f"\n[{label}] 190년 시작, {args.seeds}회 평균")
        print("경과  생존장수  혼인장수  혼인률  정실보유  여성장수혼인")
        for y in [0, 1, 3, 5, 10, 20]:
            if y > args.years: continue
            pool = statistics.mean(r[y][0] for r in runs)
            mar = statistics.mean(r[y][1] for r in runs)
            prim = statistics.mean(r[y][2] for r in runs)
            fem = statistics.mean(r[y][3] for r in runs)
            print(f"{y:>3}년 {pool:8.0f} {mar:9.1f} "
                  f"{mar/pool*100:6.2f}% {prim:8.1f} {fem:10.1f}")

if __name__ == "__main__":
    main()
