#!/usr/bin/env python3
"""첩자 잠입 자동(패스) 시뮬레이션 — 전 장수 1,094명.

현재 게임 규칙 반영 (SpyInfiltrationView / CityQuarterView / GameState):
- 자동 상한: 지력 90+ 건물 2곳, 그 아래 1곳. 목표 순서
  농지→상가→관청/궁전 순차 (앞 건물 완료해야 다음 열림).
- 정보 단계: 농지=1, +상가=2, +관청=3, 전부+탈출=4.
  따라서 자동(상한 2곳) 최대 정보 단계는 2이고, 3·4단계는
  수동으로 관청까지 조사해야 한다.
- 난이도: 농지 가장 쉽고 상가, 관청/궁전 순으로 상승
  (순찰 추가 배정 관청→상가→농지, 감시 범위 농지 0.85배·
  상가 1배·관청 1.12/궁전 1.18배, 노출 누적 0.75/1/1.3배,
  변명 질문까지 2.6/2/1.5초).
- 순찰: PatrolPlan (기본 건물당 1, 수도 궁전 2, 점수 구간 추가, 총량 상한 6).
- 변명: 지력 95~99 같은 순찰자 3회, 그 아래 1회, 지력 100 무의심.
- 무력 70+ 뒤 급습으로 순찰 무력화 가능, 무력 95+ 순찰보다 빠름.
- 자동은 발각/순찰 강화 시 성 밖으로 도망 → 포로 확률 0, 완료 정보만 획득.

조우 확률은 부채꼴 감시·회피 AI를 확률 모델로 근사한 것이다(실제 Unity
물리 시뮬레이션 아님). 건물별 기본 조우율에 순찰 수·치안을 반영하고,
지력 회피와 무력 급습으로 감소시킨다.
"""
import json, math, random, collections, statistics, pathlib

ROOT = pathlib.Path(__file__).resolve().parent.parent
OFFICERS = json.loads((ROOT / "Assets/Data/officers.json").read_text())["officers"]

CONDITIONS = {
    "소도시(치안30,중요도2,개발30)": dict(importance=2, security=30, development=30, capital=False),
    "중간도시(치안50,중요도3,개발50)": dict(importance=3, security=50, development=50, capital=False),
    "수도 고치안(치안85,중요도5,개발80)": dict(importance=5, security=85, development=80, capital=True),
}
RUNS = 300

def patrol_plan(c):
    farm = shops = 1
    office = 2 if c["capital"] else 1
    score = c["security"] + c["importance"] * 6 + c["development"] * 0.25 + (10 if c["capital"] else 0)
    extra = 3 if score >= 130 else 2 if score >= 105 else 1 if score >= 80 else 0
    if c["capital"]:
        if extra >= 2: shops = 2
        if extra >= 3: farm = 2
    else:
        if extra >= 1: office = 2
        if extra >= 2: shops = 2
        if extra >= 3: farm = 2
    return {"office": office, "market": shops, "farm": farm}

def simulate_one(intel, might, cond, patrols, rng):
    """returns (info_level, fled, buildings_done)"""
    if intel >= 100:
        done = 2  # 무의심, 상한 2곳(농지+상가) 완수
        return 2, False, done
    cap = 2 if intel >= 90 else 1
    order = ["farm", "market", "office"][:cap]
    # 난이도 농지<상가<관청/궁전: 기본 조우율 + 감시/노출 배율
    base = {"farm": 0.34 * 0.85 * 0.75,
            "market": 0.44,
            "office": (0.62 if cond["capital"] else 0.52)
                      * (1.18 if cond["capital"] else 1.12) * 1.3}
    done_kinds = []
    fled = False
    for kind in order:
        # 1) 거리 이동 구간: 변복 무효, 1초 노출 = 경보.
        #    지력 회피 AI(부채꼴 우회/대기)와 무력 급습으로 회피.
        p_seen = (base[kind] + 0.13 * (patrols[kind] - 1)) \
            * math.sqrt(max(cond["security"], 5) / 50.0)
        avoid = max(0.0, min(0.88, (intel - 25) / 85.0))
        if intel >= 70: avoid = min(0.93, avoid + 0.08)  # 순찰경로 표시
        if might >= 95: avoid = min(0.95, avoid + 0.10)  # 질주
        p_alarm = min(p_seen, 0.97) * (1.0 - avoid)
        if might >= 70:  # 뒤 급습으로 순찰 제거
            p_alarm *= 1.0 - (might - 55) / 130.0
        if rng.random() < p_alarm:
            fled = True
            break
        # 2) 건물 구역 2초 조사: 변복 유효, 순찰자별 변명 한도.
        # 변명 엄격도: 질문 간격이 짧을수록 조우 기회 증가
        strict = {"farm": 2.0 / 2.6, "market": 1.0,
                  "office": 2.0 / 1.5}[kind]
        excuse_pool = (3 if intel >= 95 else 1) * patrols[kind]
        p_enc = min(p_seen * (1.0 - intel / 250.0), 0.95)
        p_enc = min(p_enc * strict, 0.97)
        encounters = (rng.random() < p_enc) + (rng.random() < p_enc * 0.6)
        for _ in range(encounters):
            if might >= 70 and rng.random() < (might - 55) / 100.0:
                continue
            if excuse_pool > 0:
                excuse_pool -= 1
                continue
            fled = True
            break
        if fled:
            break
        done_kinds.append(kind)
    else:
        fled = False
    done = len(done_kinds)
    # 순차 접두사 = 정보 단계 (자동 상한 2라 최대 2단계)
    level = done
    return level, fled, done

def main():
    print(f"장수 {len(OFFICERS)}명, 장수당 {RUNS}회 몬테카를로")
    for name, cond in CONDITIONS.items():
        patrols = patrol_plan(cond)
        rng = random.Random(42)
        levels, flees, per_officer = collections.Counter(), 0, {}
        total = 0
        for o in OFFICERS:
            s = o["stats"]; intel, might = s["intelligence"], s["might"]
            lv = []
            for _ in range(RUNS):
                level, fled, _ = simulate_one(intel, might, cond, patrols, rng)
                levels[level] += 1; flees += fled; total += 1; lv.append(level)
            per_officer[o["name_ko"]] = (intel, might, statistics.mean(lv))
        print(f"\n[{name}] 순찰 관청{patrols['office']} 상가{patrols['market']} 농지{patrols['farm']} 총{sum(patrols.values())}")
        for lv in range(5):
            print(f"  정보 {lv}단계: {levels[lv]/total*100:5.1f}%")
        print(f"  도망(발각 후 탈출): {flees/total*100:.1f}%  포로: 0.0% (자동 규칙)")
        print(f"  평균 정보 단계: {sum(k*v for k,v in levels.items())/total:.2f}")
        # 능력치 구간별 (지력)
        print("  지력 구간별 평균 정보단계 / 2단계(자동 최대) 비율:")
        for lo, hi in [(0,49),(50,69),(70,84),(85,89),(90,94),(95,99),(100,100)]:
            group = [o for o in OFFICERS if lo <= o["stats"]["intelligence"] <= hi]
            if not group: continue
            rng2 = random.Random(7); lv_all = []
            for o in group:
                for _ in range(100):
                    lv_all.append(simulate_one(o["stats"]["intelligence"], o["stats"]["might"], cond, patrols, rng2)[0])
            print(f"    지력 {lo}-{hi} ({len(group)}명): 평균 {statistics.mean(lv_all):.2f}, 2단계 {lv_all.count(2)/len(lv_all)*100:.0f}%")
        famous = ["제갈량","사마의","조조","여포","관우","장비","조운","주유","육손","방통","곽가","순욱","유비","손권","황충","마초","허저","전위","감녕","태사자"]
        print("  유명 장수 기대 정보단계:", ", ".join(
            f"{n}(지{per_officer[n][0]}/무{per_officer[n][1]}) {per_officer[n][2]:.2f}"
            for n in famous if n in per_officer))

if __name__ == "__main__":
    main()
