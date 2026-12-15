#!/usr/bin/env python3
"""주점 도박/탐색 슬롯 RTP 시뮬레이션 (지력별)."""
import random

def tavern_slot(intel, n=200_000, seed=1):
    rng = random.Random(seed); tot = 0; wins = 0
    pb = max(0, intel - 50) / 250.0
    for _ in range(n):
        r = [rng.randrange(6) for _ in range(3)]
        if rng.random() < pb: r[1] = r[0]
        if rng.random() < pb / 3: r[2] = r[0]
        p = (8 + intel // 25) if len(set(r)) == 1 else 2 if len(set(r)) < 3 else 0
        tot += p; wins += p > 0
    return tot / n, wins / n

def tavern_roulette(intel):
    fav = max(4, min(8, 4 + intel // 25))
    table = [10, 5, 3, 2, 2, 1.5, 1.5, 1]
    ev = sum(table[:fav]) / 12 + 0.5 * 2 / 12
    return ev * (0.8 + intel / 250.0)

BASE = [8, 12, 25, 20, 30, 5]      # 용/봉황/금괴/보석/종/행운7
PAY = [16, 8, 2, 4, 1, 35]
QUALITY = [0.6, 0.5, 0.4, 0.4, 0.3, 0.9]
LINES = [(0,1,2),(3,4,5),(6,7,8),(0,3,6),(1,4,7),(2,5,8),(0,4,8),(2,4,6)]

def search_slot_rtp(intel):
    bonus = max(0, intel - 50) / 100.0
    w = [max(1.0, b * (1 + bonus * q)) for b, q in zip(BASE, QUALITY)]
    s = sum(w); p = [x / s for x in w]
    return 8 * sum(pp ** 3 * PAY[i] for i, pp in enumerate(p)) * (1 + bonus * 0.30)

def search_slot_hit(intel, n=120_000, seed=3):
    rng = random.Random(seed)
    bonus = max(0, intel - 50) / 100.0
    w = [max(1.0, b * (1 + bonus * q)) for b, q in zip(BASE, QUALITY)]
    hits = 0
    for _ in range(n):
        cells = rng.choices(range(6), weights=w, k=9)
        if any(cells[a] == cells[b] == cells[c] for a, b, c in LINES):
            hits += 1
    return hits / n

if __name__ == "__main__":
    print("지력 | 주점슬롯 RTP/당첨 | 주점룰렛 RTP | 탐색슬롯 RTP/당첨")
    for intel in [0, 30, 50, 70, 84, 90, 100]:
        rtp, hit = tavern_slot(intel)
        print(f"{intel:4d} | {rtp*100:6.1f}% / {hit*100:4.1f}% | "
              f"{tavern_roulette(intel)*100:6.1f}% | "
              f"{search_slot_rtp(intel)*100:6.1f}% / {search_slot_hit(intel)*100:4.1f}%")
