#!/usr/bin/env python3
"""도박 기대값 시뮬레이션 (지력별).

확률표는 지력과 무관하게 동일하고, 지력은 릴 속도·패링
슬로모션 정지 타이밍(줄 보정) 조작 보정으로만 작용한다.
탐색 슬롯 실현 RTP는 타이밍 성공 확률
p = min(0.55, 0.15 + 지력*0.004) 로 줄 보정을 적용한 값이다.
주사위/동전은 별도 도박이 아니라 주점 슬롯/룰렛 공개 연출이다.
야바위는 통솔 기반이라 통솔 구간으로 표기한다.
"""
import random

BASE = [8, 12, 25, 20, 30, 5]      # 용/봉황/금괴/보석/종/행운7
PAY = [16, 8, 2, 4, 1, 35]
LINES = [(0,1,2),(3,4,5),(6,7,8),(0,3,6),(1,4,7),(2,5,8),(0,4,8),(2,4,6)]

def search_base_rtp():
    p = [w / sum(BASE) for w in BASE]
    return 8 * sum(pp ** 3 * PAY[i] for i, pp in enumerate(p))

def _mult(cells):
    return sum(PAY[cells[a]] for a, b, c in LINES
               if cells[a] == cells[b] == cells[c])

def _rotate(cells, reel, rot):
    out = cells[:]
    for r in range(3):
        out[r * 3 + reel] = cells[((r + rot) % 3) * 3 + reel]
    return out

def search_realized(intel, n=60_000, seed=3):
    rng = random.Random(seed)
    charges = 1 + intel // 50
    timing = min(0.55, 0.15 + intel * 0.004)
    tot = hits = 0
    for _ in range(n):
        cells = rng.choices(range(6), weights=BASE, k=9)
        # 줄 보정은 회전당 1회, 마지막 릴에서만 (슬로모션 횟수와 별개)
        if rng.random() < timing:
            cells = max((_rotate(cells, 2, rot)
                         for rot in range(3)), key=_mult)
        m = _mult(cells)
        tot += m; hits += m > 0
    return tot / n, hits / n

def tavern_slot(intel, guest=50, n=120_000, seed=1):
    # 상대 지력은 현재 확률에 영향 없음 (90 초과 손님은 일찍 떠남)
    rng = random.Random(seed); tot = wins = 0
    pb = max(0, intel - 50) / 250.0
    for _ in range(n):
        r = [rng.randrange(6) for _ in range(3)]
        if rng.random() < pb: r[1] = r[0]
        if rng.random() < pb / 3: r[2] = r[0]
        p = (8 + intel // 25) if len(set(r)) == 1 else 2 if len(set(r)) < 3 else 0
        tot += p; wins += p > 0
    return tot / n, wins / n

def roulette_ev(intel, scale_base):
    fav = max(4, min(8, 4 + intel // 25))
    table = [10, 5, 3, 2, 2, 1.5, 1.5, 1]
    return (sum(table[:fav]) / 12 + 0.5 * 2 / 12) * (scale_base + intel / 250.0)

def shell_bet_ev(leadership, n=40_000, seed=5):
    """야바위 베팅: 등급 우수 x2, 퍼펙트 x4. 라운드 정답 확률은
    눈으로 쫓기 쉬움(통솔)과 엿보기 횟수를 근사한 값."""
    rng = random.Random(seed)
    weights = [1, 1, 1.2, 1.4, 1.6]
    peeks = 2 if leadership >= 90 else 1 if leadership >= 70 else 0
    tot = 0
    for _ in range(n):
        score = 0.0
        for r, w in enumerate(weights):
            p = min(0.95, 1/3 + leadership / 220.0 - r * 0.03)
            if r < peeks: p = 1.0
            if rng.random() < p: score += w
        score /= sum(weights)
        tot += 4 if score >= 0.9 else 2 if score >= 0.6 else 0
    return tot / n

if __name__ == "__main__":
    print(f"탐색 슬롯 기본 RTP (확률표 동일): {search_base_rtp()*100:.1f}%")
    print("지력 | 탐색슬롯 실현RTP/당첨 | 주점슬롯 RTP/당첨 | 주점룰렛 | 상업룰렛")
    for intel in [0, 50, 70, 84, 90, 91, 100]:
        rtp, hit = search_realized(intel)
        trtp, thit = tavern_slot(intel)
        print(f"{intel:4d} | {rtp*100:6.1f}% / {hit*100:4.1f}% | "
              f"{trtp*100:6.1f}% / {thit*100:4.1f}% | "
              f"{roulette_ev(intel, 0.8)*100:6.1f}% | "
              f"{roulette_ev(intel, 1.0)*100:6.1f}%")
    print("상대 지력 50/70/90: 주점 확률 동일 (90 초과 손님은 판돈 커지기 전 퇴장)")
    print("통솔 | 야바위 베팅 EV")
    for lead in [0, 50, 70, 90, 100]:
        print(f"{lead:4d} | {shell_bet_ev(lead)*100:6.1f}%")
