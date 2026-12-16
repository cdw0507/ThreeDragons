#!/usr/bin/env python3
"""ThreeDragons 처형 악명/포로 처우 밸런스 시뮬레이션.

목적: 처형 불이익이 과해 AI가 무조건 석방만 고르게 되는지,
칭왕 이상(영토 확장으로 포로가 자주 생김) 세력의 군주/국가
신뢰도가 디플레이션으로만 가는지, 군주 매력이 클수록 처형
대신 감옥/석방을 잘 고르는지를 옛 규칙과 새 규칙으로 비교합니다.

게임 식 근사(GameState):
- 포로 등용 확률/월 = 15 + 군주매력/2 - 최고능력/3
  + 수감개월*2(최대30) - 유효악명/3, 5~90%.
- 옛 규칙: 악명 증가 10+유명도(최고능력85+6/70+3)+기존악명/10,
  3개월에 1 감소. 처형은 배신 기록이라 군주 신뢰도
  -(6+유명도/2+기존악명/25+배신누적가산)이고 회복이 12개월
  막힙니다. 감옥이 꽉 찼을 때만 처형/석방(신뢰도 낮을수록
  처형, 악명/4만큼 꺼림), 장기 수감은 6개월에 몸값/석방.
- 새 규칙: 악명 증가는 체감(기존 악명이 높을수록 증가폭 감소),
  유효악명은 30 초과분이 1/3만 반영되는 소프트 캡이라 불이익
  상한이 있습니다. 악명은 비례 감쇠(월 악명/20 + 격월 1)로
  옅어지고, 석방(-4)/몸값(-2)/포로 등용(-2)/외교 성공 같은
  관용·화해 행위로도 줄어듭니다. 처형은 배신이 아니라 군주
  신뢰도 -2~-4만이라 회복(+1/3개월, 상한 70)이 막히지
  않습니다. AI 처형 확률은 군주 신뢰도·매력(매력 높을수록
  처형 대신 수감/석방)·유효악명·포로 위협(유명 장수/원래
  군주)으로 정해지고, 매력 80+는 상한이 걸립니다. 매력 높은
  군주는 위협 낮은 포로를 바로 석방하기도 하고, 장기 수감도
  오래 참으며 등용을 시도하다 석방을 몸값보다 선호합니다.

가정: 칭왕 이상은 확장 전쟁으로 월 0.5명, 그 이하는 월
0.25명 포로가 생깁니다. 감옥 총 정원은 칭왕 6명/이하 3명
근사(도시별 2~12명의 합 중 실제로 포로가 몰리는 전선 도시
기준). 포로 최고능력은 평균 65, 표준편차 15.

사용법: python3 tools/simulate_execution_infamy.py [--seeds 400] [--years 20]
"""
import argparse, random, statistics

def clamp(v, lo, hi):
    return max(lo, min(hi, v))

def fame(maxstat):
    return 6 if maxstat >= 85 else 3 if maxstat >= 70 else 0

def eff_infamy(raw, new):
    if not new:
        return raw
    return raw if raw <= 30 else 30 + (raw - 30) // 3

def charm_bias(charm):
    return int((clamp(charm, 0, 100) - 50) / 2)

def ai_execute_chance(trust, charm, infamy, maxstat, origin_ruler,
                      title_rank, new):
    if not new:
        base = 35 if trust < 35 else 15 if trust < 50 else 5
        return max(0, base - infamy // 4)
    base = 28 if trust < 35 else 14 if trust < 50 else 6
    threat = 8 if maxstat >= 85 else 4 if maxstat >= 70 else 0
    chance = (base - charm_bias(charm)
              - eff_infamy(infamy, True) // 4 + threat
              + (6 if origin_ruler else 0)
              + (3 if title_rank >= 1 and threat > 0 else 0))
    chance = clamp(chance, 1, 55)
    if charm >= 90:
        chance = min(chance, 8)
    elif charm >= 80:
        chance = min(chance, 15)
    return chance

def run_one(rng, charm, trust0, title_rank, years, new):
    trust = trust0
    infamy = 0
    betrayals = 0
    last_betrayal = -999
    prisoners = []  # [maxstat, months, origin_ruler]
    counts = dict(captured=0, execute=0, release=0, ransom=0,
                  recruit=0, imprison=0)
    trust_hist = {}
    infamy_hist = {}
    capacity = 6 if title_rank >= 1 else 3
    capture_rate = 0.5 if title_rank >= 1 else 0.25

    def do_release(kind):
        nonlocal trust, infamy
        counts[kind] += 1
        if new:
            infamy = max(0, infamy - (4 if kind == "release" else 2))
            # 관용 신뢰도 이득은 70까지만: 석방 farming으로
            # 신뢰도 100을 만드는 인플레이션을 막습니다.
            if trust < 70:
                trust = min(70, trust
                            + (2 if kind == "release" else 1))
        elif kind == "release":
            trust = clamp(trust + 3, 0, 100)  # 옛 규칙: 상한 없음

    def do_execute(maxstat):
        nonlocal trust, infamy, betrayals, last_betrayal
        counts["execute"] += 1
        f = fame(maxstat)
        if new:
            gain = max(2, (7 + f) * (100 - infamy) // 100)
            infamy = min(100, infamy + gain)
            trust = clamp(trust - (2 + f // 3), 0, 100)
        else:
            gain = 10 + f + infamy // 10
            severity = 6 + f // 2 + infamy // 25
            infamy = min(100, infamy + gain)
            betrayals += 1
            last_betrayal = month
            trust = clamp(trust - (severity
                                   + min(10, (betrayals - 1) * 2)),
                          0, 100)

    for month in range(years * 12):
        # 포로 발생
        if rng.random() < capture_rate:
            maxstat = clamp(rng.gauss(65, 15), 30, 100)
            origin_ruler = rng.random() < 0.03
            counts["captured"] += 1
            if len(prisoners) >= capacity:
                # 감옥이 꽉 차면 처형/석방만
                chance = ai_execute_chance(
                    trust, charm, infamy, maxstat, origin_ruler,
                    title_rank, new)
                if rng.random() * 100 < chance:
                    do_execute(maxstat)
                else:
                    do_release("release")
            elif (new and maxstat < 75 and rng.random() * 100
                    < clamp(2 + charm_bias(charm), 0, 30)):
                # 매력 높은 군주는 위협 낮은 포로를 바로 석방
                do_release("release")
            else:
                counts["imprison"] += 1
                prisoners.append([maxstat, 0, origin_ruler])
        # 수감 포로 월간 처리: 등용 시도, 오래되면 정리
        still = []
        for maxstat, months, origin_ruler in prisoners:
            months += 1
            recruit = clamp(15 + charm // 2 - maxstat // 3
                            + min(30, months * 2)
                            - eff_infamy(infamy, new) // 3, 5, 90)
            if months >= 1 and rng.random() * 100 < recruit:
                counts["recruit"] += 1
                if new:
                    infamy = max(0, infamy - 2)
                continue
            patience = 6
            if new:
                bias = charm_bias(charm)
                patience = 6 + max(0, bias) // 4 - (2 if bias < 0
                                                    else 0)
            if months >= patience:
                if new:
                    chance = ai_execute_chance(
                        trust, charm, infamy, maxstat,
                        origin_ruler, title_rank, True) // 2
                    if rng.random() * 100 < chance:
                        do_execute(maxstat)
                        continue
                    release_chance = clamp(30 + charm_bias(charm),
                                           5, 70)
                    do_release("release"
                               if rng.random() * 100 < release_chance
                               else "ransom")
                else:
                    do_release("ransom" if rng.random() < 0.5
                               else "release")
                continue
            still.append([maxstat, months, origin_ruler])
        prisoners = still
        # 신뢰도 회복/악명 감쇠
        if month % 3 == 0:
            if (not new and month - last_betrayal < 12):
                pass  # 배신 후 12개월 회복 차단(옛 규칙)
            elif trust < 70:
                trust += 1
        if new:
            infamy = max(0, infamy - (infamy // 20
                                      + (1 if month % 2 == 0
                                         else 0)))
        elif month % 3 == 0 and infamy > 0:
            infamy -= 1
        if (month + 1) % 60 == 0:
            trust_hist[(month + 1) // 12] = trust
            infamy_hist[(month + 1) // 12] = infamy
    counts["still_prison"] = len(prisoners)
    return counts, trust_hist, infamy_hist

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--seeds", type=int, default=400)
    ap.add_argument("--years", type=int, default=20)
    args = ap.parse_args()
    scenarios = [
        ("칭왕이상 매력20 신뢰45", 20, 45, 1),
        ("칭왕이상 매력50 신뢰60", 50, 60, 1),
        ("칭왕이상 매력80 신뢰65", 80, 65, 1),
        ("칭왕이상 매력95 신뢰70", 95, 70, 1),
        ("칭왕이하 매력50 신뢰60", 50, 60, 0),
    ]
    for label, charm, trust0, title in scenarios:
        for new in (False, True):
            all_counts = []
            trust_at = {5: [], 10: [], 20: []}
            infamy_at = {5: [], 10: [], 20: []}
            for seed in range(args.seeds):
                rng = random.Random(seed * 7919 + charm)
                counts, th, ih = run_one(rng, charm, trust0, title,
                                         args.years, new)
                all_counts.append(counts)
                for y in trust_at:
                    if y in th:
                        trust_at[y].append(th[y])
                        infamy_at[y].append(ih[y])
            def avg(key):
                return statistics.mean(c[key] for c in all_counts)
            cap = avg("captured")
            def pct(key):
                return 100 * avg(key) / cap if cap else 0
            print(f"{label} {'새규칙' if new else '옛규칙'}: "
                  f"포로 {cap:.0f}명 처형 {pct('execute'):.1f}% "
                  f"석방 {pct('release'):.1f}% 몸값 {pct('ransom'):.1f}% "
                  f"등용 {pct('recruit'):.1f}% "
                  f"수감경유 {pct('imprison'):.1f}% | "
                  f"군주신뢰 5/10/20년 "
                  f"{statistics.mean(trust_at[5]):.0f}/"
                  f"{statistics.mean(trust_at[10]):.0f}/"
                  f"{statistics.mean(trust_at[20]):.0f} | "
                  f"악명 5/10/20년 "
                  f"{statistics.mean(infamy_at[5]):.0f}/"
                  f"{statistics.mean(infamy_at[10]):.0f}/"
                  f"{statistics.mean(infamy_at[20]):.0f}")

def forced_execution(rng, years, new, execute_famous_only=True):
    """칭왕 이상 확장 중 유명 포로를 처형하는 성향의 군주:
    신뢰도/악명이 어디서 균형을 잡는지 봅니다."""
    trust, infamy, betrayals, last_betrayal = 70, 0, 0, -999
    executed = released = 0
    hist = {}
    for month in range(years * 12):
        if rng.random() < 0.5:  # 월 0.5명 포로
            maxstat = clamp(rng.gauss(65, 15), 30, 100)
            if not execute_famous_only or maxstat >= 70:
                executed += 1
                f = fame(maxstat)
                if new:
                    infamy = min(100, infamy + max(
                        2, (7 + f) * (100 - infamy) // 100))
                    trust = clamp(trust - (2 + f // 3), 0, 100)
                else:
                    severity = 6 + f // 2 + infamy // 25
                    infamy = min(100, infamy + 10 + f + infamy // 10)
                    betrayals += 1
                    last_betrayal = month
                    trust = clamp(trust - (severity + min(
                        10, (betrayals - 1) * 2)), 0, 100)
            else:
                released += 1
                if new:
                    infamy = max(0, infamy - 4)
                    if trust < 70:
                        trust = min(70, trust + 2)
                else:
                    trust = clamp(trust + 3, 0, 100)
        if month % 3 == 0:
            if new or month - last_betrayal >= 12:
                if trust < 70:
                    trust += 1
        if new:
            infamy = max(0, infamy - (infamy // 20
                                      + (1 if month % 2 == 0 else 0)))
        elif month % 3 == 0 and infamy > 0:
            infamy -= 1
        if (month + 1) % 60 == 0:
            hist[(month + 1) // 12] = (trust, infamy)
    return executed, released, hist

if __name__ == "__main__":
    main()
    print()
    for label, famous_only in (("유명 포로만 처형", True),
                               ("포로 전원 처형", False)):
        for new in (False, True):
            rows = [forced_execution(random.Random(s * 104729),
                                     20, new, famous_only)
                    for s in range(400)]
            def mean_hist(y, i):
                return statistics.mean(r[2][y][i] for r in rows)
            print(f"칭왕이상 {label} {'새규칙' if new else '옛규칙'}: "
                  f"20년 처형 {statistics.mean(r[0] for r in rows):.0f}명 "
                  f"석방 {statistics.mean(r[1] for r in rows):.0f}명 | "
                  f"군주신뢰 5/10/20년 {mean_hist(5,0):.0f}/"
                  f"{mean_hist(10,0):.0f}/{mean_hist(20,0):.0f} | "
                  f"악명 5/10/20년 {mean_hist(5,1):.0f}/"
                  f"{mean_hist(10,1):.0f}/{mean_hist(20,1):.0f}")
