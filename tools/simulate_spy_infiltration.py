#!/usr/bin/env python3
"""첩자 잠입 자동(패스) 시뮬레이션 — 전 장수 1,094명.

현재 게임 규칙 (GameState.AutoInfiltrationDanger01 /
RollAutoInfiltrationBuildings, SpyInfiltrationView.PassAuto):
- 자동 상한 없음. 농지→상가→관청/궁전 순차 시도.
- 전체 위험율 기본값 = (100-지력)% (지력 90→10%, 0→100%,
  100→0%). 무력은 발각을 줄이지 않고 발각 후 포로/도망을
  정합니다: 조건부 포로 = 0.90*((100-무력)/100)^1.35 *
  (0.85+치안/500+수도 0.08), 상한 95%. 무력 100→0%,
  무력 0→소도시 약 82%·수도 고치안 약 95%.
  고지력+고무력이면 안 걸림+걸려도 안 잡힘이 중첩됩니다.
  명마 소지 시 자동 포로 확률 0, 수동 그물/포위 포획도
  무효이며 도망이 보장됩니다 (소지 여부는 게임 상태라
  전 장수 분포에는 미포함, 앵커로만 표시).
- 도시 치안·수도 여부는 위험 지수로 보정:
  cityFactor = 0.55 + 치안/100*0.35 + (수도 0.15),
  전체위험 = 1-(1-기본위험)^cityFactor.
  수도+치안85 지수 약 1.0 → 지력 90(무력 50) 위험 약 10%.
  지력 0은 어느 도시든 100% 위험.
- 건물별 조건부 위험은 전체 위험을 농지 18%·상가 32%·
  관청/궁전 50% 비중으로 나눠 난이도 농지<상가<관청,
  세 건물 전부 무사할 확률 = 1-전체위험.
- 위험 실현 시 완료한 정보만 들고 도망 시도, 무력이
  낮으면 포로가 될 수 있습니다.
  정보 단계: 농지=1, +상가=2, +관청=3, 전부+탈출=4.
"""
import json, collections, statistics, pathlib, random

ROOT = pathlib.Path(__file__).resolve().parent.parent
OFFICERS = json.loads((ROOT / "Assets/Data/officers.json").read_text())["officers"]

CONDITIONS = {
    "소도시(치안30)": dict(security=30, capital=False),
    "중간도시(치안50)": dict(security=50, capital=False),
    "수도 고치안(치안85)": dict(security=85, capital=True),
}
RUNS = 300
WEIGHTS = [0.18, 0.32, 0.50]  # 농지, 상가, 관청/궁전

def danger(intel, might, cond):
    base = (100.0 - max(0.0, min(100.0, intel))) / 100.0
    if base <= 0: return 0.0
    if base >= 1: return 1.0
    factor = 0.55 + cond["security"] / 100.0 * 0.35 + (0.15 if cond["capital"] else 0)
    return 1.0 - (1.0 - base) ** factor

def capture01(might, cond, has_horse=False):
    if has_horse: return 0.0
    m = max(0.0, min(100.0, might))
    if m >= 100: return 0.0
    base = 0.90 * ((100.0 - m) / 100.0) ** 1.35
    mul = 0.85 + cond["security"] / 500.0 + (0.08 if cond["capital"] else 0)
    return max(0.0, min(0.95, base * mul))

def simulate_one(intel, might, cond, rng):
    """returns (info_level, fled, captured, buildings_done)"""
    total = danger(intel, might, cond)
    done = 3
    for i, w in enumerate(WEIGHTS):
        p = 1.0 if total >= 1 else 0.0 if total <= 0 else 1.0 - (1.0 - total) ** w
        if rng.random() < p:
            done = i
            break
    detected = done < 3
    captured = detected and rng.random() < capture01(might, cond)
    fled = detected and not captured
    level = 4 if done == 3 else done
    return level, fled, captured, done

def main():
    cap = CONDITIONS["수도 고치안(치안85)"]
    print(f"장수 {len(OFFICERS)}명, 장수당 {RUNS}회 몬테카를로")
    print("앵커 검증 (무력 50): "
          f"지력90 수도 위험 {danger(90,50,cap)*100:.1f}%, "
          f"지력0 수도 {danger(0,50,cap)*100:.1f}%, "
          f"지력0 소도시 {danger(0,50,CONDITIONS['소도시(치안30)'])*100:.1f}%, "
          f"지력100 수도 {danger(100,50,cap)*100:.1f}%")
    print("포로 앵커 (발각 시, 수도): " + ", ".join(
        f"무력{m} {capture01(m,cap)*100:.1f}%"
        for m in [0,50,70,90,95,100]))
    print(f"명마 소지 시 발각 시 포로: {capture01(0,cap,True)*100:.1f}% (도망 보장)")
    for name, cond in CONDITIONS.items():
        rng = random.Random(42)
        levels, flees, caps, per_officer = collections.Counter(), 0, 0, {}
        total = 0
        for o in OFFICERS:
            s = o["stats"]; intel, might = s["intelligence"], s["might"]
            lv = []
            for _ in range(RUNS):
                level, fled, captured, _ = simulate_one(intel, might, cond, rng)
                levels[level] += 1; flees += fled; caps += captured; total += 1; lv.append(level)
            per_officer[o["name_ko"]] = (intel, might, statistics.mean(lv),
                                         lv.count(4) / len(lv) * 100)
        print(f"\n[{name}]")
        for lv in range(5):
            print(f"  정보 {lv}단계: {levels[lv]/total*100:5.1f}%")
        print(f"  도망(발각 후 탈출): {flees/total*100:.1f}%  포로: {caps/total*100:.1f}%")
        print(f"  평균 정보 단계: {sum(k*v for k,v in levels.items())/total:.2f}")
        print("  지력 구간별 4단계 / 도망 / 평균단계:")
        for lo, hi in [(0,49),(50,69),(70,84),(85,89),(90,94),(95,99),(100,100)]:
            group = [o for o in OFFICERS if lo <= o["stats"]["intelligence"] <= hi]
            if not group: continue
            rng2 = random.Random(7); lv_all, fl, cp = [], 0, 0
            for o in group:
                for _ in range(200):
                    level, fled, captured, _ = simulate_one(
                        o["stats"]["intelligence"], o["stats"]["might"], cond, rng2)
                    lv_all.append(level); fl += fled; cp += captured
            print(f"    지력 {lo}-{hi} ({len(group)}명): "
                  f"4단계 {lv_all.count(4)/len(lv_all)*100:.0f}%, "
                  f"도망 {fl/len(lv_all)*100:.0f}%, "
                  f"포로 {cp/len(lv_all)*100:.1f}%, "
                  f"평균 {statistics.mean(lv_all):.2f}")
        print("  무력 구간별 발각 시 포로(조건부) / 전체 포로 / 도망:")
        for lo, hi in [(0,49),(50,69),(70,84),(85,89),(90,94),(95,99),(100,100)]:
            group = [o for o in OFFICERS if lo <= o["stats"]["might"] <= hi]
            if not group: continue
            rng3 = random.Random(11); det, fl, cp = 0, 0, 0
            for o in group:
                for _ in range(200):
                    level, fled, captured, _ = simulate_one(
                        o["stats"]["intelligence"], o["stats"]["might"], cond, rng3)
                    det += fled or captured; fl += fled; cp += captured
            n = len(group) * 200
            print(f"    무력 {lo}-{hi} ({len(group)}명): "
                  f"발각 시 포로 {cp/det*100 if det else 0:.1f}%, "
                  f"전체 포로 {cp/n*100:.1f}%, 도망 {fl/n*100:.1f}%")
        both = [o for o in OFFICERS if o["stats"]["intelligence"] >= 75
                and o["stats"]["might"] >= 75]
        if both:
            rng4 = random.Random(13); lv_all, fl, cp = [], 0, 0
            for o in both:
                for _ in range(300):
                    level, fled, captured, _ = simulate_one(
                        o["stats"]["intelligence"], o["stats"]["might"], cond, rng4)
                    lv_all.append(level); fl += fled; cp += captured
            n = len(lv_all)
            print(f"  문무겸비(지력·무력 75+, {len(both)}명): "
                  f"4단계 {lv_all.count(4)/n*100:.0f}%, 도망 {fl/n*100:.1f}%, "
                  f"포로 {cp/n*100:.2f}%, 평균 {statistics.mean(lv_all):.2f}")
        famous = ["제갈량","사마의","조조","여포","관우","장비","조운","주유","육손","방통","곽가","순욱","유비","손권","황충","마초","허저","전위","감녕","태사자"]
        print("  유명 장수 기대 정보단계(4단계%):", ", ".join(
            f"{n}(지{per_officer[n][0]}/무{per_officer[n][1]}) "
            f"{per_officer[n][2]:.2f}({per_officer[n][3]:.0f}%)"
            for n in famous if n in per_officer))

if __name__ == "__main__":
    main()
