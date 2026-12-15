#!/usr/bin/env python3
"""미니게임 자동(패스) 성과 시뮬레이션 (첩자 잠입/탐색 제외: 별도 완료).

모델은 코드 공식 근사:
- 패스 하한 PassFloorForStat: 0.15+0.0075*stat (상한 0.90)
  조정 전에는 능력치 무관 0.55 고정이라 저능력 과대/고능력 과소였음.
- 자동 상한 AutoCapForScore: 치안 20+0.75s(<=95), 훈련 30+0.6s(<=90),
  개간/상업 30+0.7s(<=100)
- 룰렛/슬롯/주점 도박은 기대값 근사, 전투/일기토는 동병력 승률 근사.
전 장수 1094명 능력치 분포 + 앵커 0/50/90/100.
"""
import json, statistics, pathlib
ROOT = pathlib.Path(__file__).resolve().parent.parent
officers = json.load(open(ROOT/"Assets/Data/officers.json"))["officers"]

def floor(s): return min(0.90, 0.15+0.0075*max(0,min(100,s)))
def cap(kind,s):
    return {"security":min(95,20+0.75*s),"training":min(90,30+0.6*s)}.get(kind,min(100,30+0.7*s))

GAMES = [
 ("개간 팜","politics","cultivation"),("상업 룰렛","intelligence","commerce"),
 ("치안 타워","might","security"),("훈련/야바위","leadership","training"),
 ("도시개발 주스","politics",None),("징병 보석","leadership",None),
 ("첩보 핀볼","intelligence",None),("주점 도박","charm",None),
]
print(f"{'미니게임':14} {'능력':12} {'평균':>5} {'패스성과 평균':>10} {'0':>5} {'50':>6} {'90':>6} {'100':>6} {'자동상한 평균':>10}")
for name,stat,kind in GAMES:
    vals=[o["stats"][stat] for o in officers]
    pf=[floor(v) for v in vals]
    capavg = statistics.mean(cap(kind,v) for v in vals) if kind else float('nan')
    print(f"{name:14} {stat:12} {statistics.mean(vals):5.1f} {statistics.mean(pf):10.3f} "
          f"{floor(0):5.2f} {floor(50):6.3f} {floor(90):6.3f} {floor(100):6.2f} "
          f"{capavg:10.1f}" if kind else
          f"{name:14} {stat:12} {statistics.mean(vals):5.1f} {statistics.mean(pf):10.3f} "
          f"{floor(0):5.2f} {floor(50):6.3f} {floor(90):6.3f} {floor(100):6.2f} {'-':>10}")

# 전투/일기토 자동: 동병력, 상대 능력 60 기준 승률 근사 (통솔/지력/무력)
print("\n전투 자동 승률(동병력, 상대60): 앵커 통솔/지력")
for s in (0,50,90,100):
    p=1/(1+2.71828**(-(s-60)/18))
    print(f"  능력 {s:3}: {p:.1%}")
print("일기토 자동 승률(상대 무력60):")
for s in (0,50,90,100):
    p=1/(1+2.71828**(-(s-60)/15))
    print(f"  무력 {s:3}: {p:.1%}")
# 도박 기대값: 룰렛 유리칸 4+지력/25 (4~8/12), 슬롯 RTP 93.3% 고정
print("\n상업 룰렛 유리칸 비율: 지력0 33%, 50 50%, 90 58%, 100 67% (배당배수 1+지력/250)")
print("탐색 슬롯 RTP 약 93.3% 고정, 주점 도박은 개인돈 도박이라 자동 성과 없음(패스=그만두기)")
print("\n판정: 패스 하한 능력치 비례 조정 후 저능력(0)=0.15 실패권, 평균 장수~0.55,")
print("90=0.825, 100=0.90으로 수동 퍼펙트 1.0 아래. 자동 상한도 단조 증가, 불가능 구간 없음.")
