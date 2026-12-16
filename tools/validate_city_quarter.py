#!/usr/bin/env python3
"""전 도시 쿼터뷰 레이아웃 전수 검증.

CityQuarterView.Generate와 같은 규칙(슬롯/지터/크기 상한)을 재현해
120개 도시 x 수치 조합(최소/중간/최대)에서 건물 범위·겹침을 검사한다.
슬롯 좌표를 바꾸면 CityQuarterView.cs와 이 파일을 함께 바꿀 것.
"""
import json
import math
import os
import sys
from collections import deque

ARENA_W, ARENA_H = 1180.0, 600.0
SLOT_POS = [
    (0, 160), (-402, 160), (402, 160), (-402, -20), (402, -20),
    (-150, -20), (150, -20), (-402, -160), (402, -160),
    (-150, -160), (150, -160), (0, -256),
]
SLOT_MAX = [
    (280, 170), (260, 170), (260, 170), (260, 110), (260, 110),
    (180, 110), (180, 110), (260, 90), (260, 90),
    (180, 90), (180, 90), (150, 52),
]
# 슬롯별 순찰 루프 (minX, minY, maxX, maxY): 전부 도로 회랑 위
SLOT_ROUTE = [
    (-256, 55, 256, 262), (-545, 55, -256, 262),
    (256, 55, 545, 262), (-545, -95, -256, 55),
    (256, -95, 545, 55), (-256, -95, 0, 55),
    (0, -95, 256, 55), (-545, -218, -256, -95),
    (256, -218, 545, -95), (-256, -218, 0, -95),
    (0, -218, 256, -95), (-256, -218, 256, -218),
]
SOLID = {"Barracks", "Warehouse", "Market", "Tavern", "Residence",
         "Houses", "Academy", "Landmark", "Gate"}
LANDMARKS = {
    "luoyang", "changan", "xuchang", "ye", "chengdu", "jianye",
    "wuchang", "xiangyang", "hanzhong", "tongguan", "hulao",
    "jiameng", "jiangling", "chaisang", "beiping", "dunhuang",
    "nanzhong", "liaodong",
}


def hash_seed(city_id):
    h = 2166136261
    for ch in city_id:
        h ^= ord(ch)
        h = (h * 16777619) & 0xFFFFFFFF
    return h & 0x7FFFFFFF


class Rng:
    def __init__(self, seed):
        self.s = seed

    def next(self, maxv):
        self.s = (self.s * 1103515245 + 12345) & 0x7FFFFFFF
        return self.s % maxv if maxv > 0 else 0


def template_for(city, is_capital):
    t = city.get("terrain") or []
    if is_capital or "capital" in t:
        return "CapitalPalace"
    if "desert" in t or "oasis" in t:
        return "DesertOasis"
    if "coast" in t or "island" in t:
        return "CoastalPort"
    if any(x in t for x in ("mountain", "pass", "gorge", "plateau")):
        return "MountainFortress"
    if "lake" in t or "basin" in t:
        return "LakeBasin"
    if "frontier" in t or "steppe" in t or city["importance"] <= 2:
        return "FrontierTown"
    if "river" in t:
        return "Riverbank"
    return "PlainMetropolis"


def generate(city, stats, is_capital):
    imp = max(1, min(5, city["importance"]))
    cult, com, sec, train, dev, morale, troops = stats
    template = template_for(city, is_capital)
    rng = Rng(hash_seed(city["id"]))
    swap = template in ("Riverbank", "CoastalPort") and rng.next(2) == 0
    buildings = []

    def add(slot, kind, w, h):
        w = min(w, SLOT_MAX[slot][0])
        h = min(h, SLOT_MAX[slot][1])
        x = SLOT_POS[slot][0] + rng.next(9) - 4
        y = SLOT_POS[slot][1] + rng.next(7) - 3
        buildings.append((kind, x, y, w, h, slot))

    add(0, "Palace" if is_capital else "Office",
        (235 if is_capital else 195) + imp * 9,
        (140 if is_capital else 115) + imp * 6)
    add(2 if swap else 1, "Farm", 185 + cult * 0.75, 115 + cult * 0.55)
    add(1 if swap else 2, "Shops", 185 + com * 0.75, 115 + com * 0.55)
    add(3, "Barracks", 175 + train * 0.6 + min(25, troops // 400),
        80 + train * 0.3)
    add(4, "Warehouse", 170 + (com + dev) * 0.4, 80 + dev * 0.3)
    add(5, "Market", 125 + com * 0.55, 75 + com * 0.35)
    add(6, "Tavern", 120 + morale * 0.45 + com * 0.15, 75 + morale * 0.3)
    office_w = min(280, (235 if is_capital else 195) + imp * 9)
    office_h = min(170, (140 if is_capital else 115) + imp * 6)
    # 자택은 관청/궁전보다 작게 (직급 크기 조정 때도 동일 상한)
    add(7, "Residence", min(170 + imp * 14, office_w - 28),
        min(70 + imp * 4, office_h - 30))
    add(8, "Houses", 170 + dev * 0.8, 68 + dev * 0.22)
    add(9, "Academy", 130 + dev * 0.5, 62 + dev * 0.22)
    if city["id"] in LANDMARKS:
        add(10, "Landmark", 150 + imp * 6, 80)
    else:
        add(10, "Houses", 130 + dev * 0.5, 62 + dev * 0.22)
    add(11, "Gate", 130 + sec * 0.2, 52)
    return template, buildings


def patrol_plan(imp, sec, dev, is_capital):
    """CityQuarterView.PatrolPlan과 동일. (농지, 상가, 관청)"""
    farm = shops = 1
    office = 2 if is_capital else 1
    score = sec + imp * 6 + dev * 0.25 + (10 if is_capital else 0)
    extra = 3 if score >= 130 else 2 if score >= 105 else \
        1 if score >= 80 else 0
    if is_capital:
        if extra >= 2:
            shops = 2
        if extra >= 3:
            farm = 2
    else:
        if extra >= 1:
            office = 2
        if extra >= 2:
            shops = 2
        if extra >= 3:
            farm = 2
    return farm, shops, office


def cone_range(total):
    return 175 if total >= 6 else 185 if total >= 5 else 195


def detail_total(city, stats, is_capital):
    """건물 세부 개수 합계 (CityQuarterView.Generate와 동일 공식)"""
    imp = max(1, min(5, city["importance"]))
    cult, com, sec, train, dev, morale, troops = stats
    houses = 3 + dev // 12 + imp + morale // 25
    return (imp + (3 + cult // 10) + (3 + com // 9) +
            (2 + train // 30) + (2 + dev // 34) +
            (3 + com // 12) + (2 + morale // 34) + imp +
            houses + (3 + dev // 14 + com // 20) +
            (1 if city["id"] in LANDMARKS
             else max(2, houses - 3)) + 1)


_reach_cache = {}


def reachable(buildings, start, goal):
    # 지터(±4)는 도달 여부에 영향이 없어 슬롯·크기로 캐싱
    key = (tuple((k, slot, round(w), round(h))
                 for k, x, y, w, h, slot in buildings),
           round(goal[0] / 100), round(goal[1] / 100))
    if key in _reach_cache:
        return _reach_cache[key]
    result = _reachable(buildings, start, goal)
    _reach_cache[key] = result
    return result


def _reachable(buildings, start, goal):
    """격자 BFS: 단단한 건물을 피해 성문에서 건물 중심 도달 가능?"""
    step = 20.0
    solids = [(x - w / 2 - 14, y - h / 2 - 14,
               x + w / 2 + 14, y + h / 2 + 14)
              for k, x, y, w, h, slot in buildings if k in SOLID]

    def blocked(px, py):
        return any(a <= px <= c and b <= py <= d
                   for a, b, c, d in solids)
    seen = {start}
    q = deque([start])
    while q:
        x, y = q.popleft()
        if math.hypot(x - goal[0], y - goal[1]) <= step:
            return True
        for dx, dy in ((step, 0), (-step, 0), (0, step), (0, -step)):
            nx, ny = x + dx, y + dy
            if (nx, ny) in seen or blocked(nx, ny):
                continue
            if abs(nx) > ARENA_W / 2 - 20 or \
                    abs(ny) > ARENA_H / 2 - 20:
                continue
            seen.add((nx, ny))
            q.append((nx, ny))
    return False


def _route_pos(route, frac):
    segs = [math.dist(route[i], route[(i + 1) % len(route)])
            for i in range(len(route))]
    d = frac * sum(segs)
    for i, seg in enumerate(segs):
        if d <= seg:
            a, b = route[i], route[(i + 1) % len(route)]
            t = d / seg if seg else 0
            return ((a[0] + (b[0] - a[0]) * t,
                     a[1] + (b[1] - a[1]) * t),
                    ((b[0] - a[0]) / seg, (b[1] - a[1]) / seg))
        d -= seg
    return route[0], (0, -1)


_safe_cache = {}


def safe_window(plan, sec):
    """전 순찰 부채꼴이 건물 중심을 비추지 않는 최장 연속 시간.

    최악 조건: 순찰 속도 지터 최대(1.15배), 같은 건물 2명은
    위상 반 바퀴 분산(구현과 동일). 조사 2초 + 여유 0.2초
    이상의 시간창이 세 건물 모두에 있어야 지력형이 변명 없이
    조사 가능하고, 무력형은 급습·변복으로 더 쉬워진다.
    """
    key = (plan, sec)
    if key in _safe_cache:
        return _safe_cache[key]
    total = sum(plan)
    rng = cone_range(total)
    speed = (86 + sec * 0.30) * 1.15
    # (루트, 중심, 인원) 농지/상가/관청 슬롯 1/2/0
    targets = [(1, (-402, 160), plan[0]),
               (2, (402, 160), plan[1]),
               (0, (0, 160), plan[2])]
    patrols = []
    for slot, center, count in targets:
        r = SLOT_ROUTE[slot]
        route = [(r[0], r[1]), (r[2], r[1]), (r[2], r[3]),
                 (r[0], r[3])]
        per = sum(math.dist(route[i], route[(i + 1) % 4])
                  for i in range(4))
        for i in range(count):
            patrols.append((route, per, i / count if count > 1
                            else 0.0))
    dt = 0.1
    horizon = 40.0
    cos_half = math.cos(math.radians(33))
    result = {}
    for slot, center, count in targets:
        best = cur = 0.0
        t = 0.0
        while t < horizon:
            covered = False
            for route, per, phase in patrols:
                pos, facing = _route_pos(
                    route, (phase + t * speed / per) % 1.0)
                vx, vy = center[0] - pos[0], center[1] - pos[1]
                d = math.hypot(vx, vy)
                if 1 < d <= rng and \
                        (vx * facing[0] + vy * facing[1]) / d \
                        >= cos_half:
                    covered = True
                    break
            cur = 0.0 if covered else cur + dt
            best = max(best, cur)
            t += dt
        result[slot] = best
    _safe_cache[key] = result
    return result



def _seg_rect(a, b, rect):
    minx, miny, maxx, maxy = rect
    dx, dy = b[0] - a[0], b[1] - a[1]
    t0, t1 = 0.0, 1.0
    for pp, q in ((-dx, a[0] - minx), (dx, maxx - a[0]),
                  (-dy, a[1] - miny), (dy, maxy - a[1])):
        if abs(pp) < 1e-9:
            if q < 0:
                return False
        else:
            t = q / pp
            if pp < 0:
                if t > t1:
                    return False
                t0 = max(t0, t)
            else:
                if t < t0:
                    return False
                t1 = min(t1, t)
    return t0 < t1


def _road_graph():
    xs = [-545, -256, 0, 256, 545]
    ys = [262, 55, -95, -218]
    nodes, index = [], {}
    for yi, y in enumerate(ys):
        for xi, x in enumerate(xs):
            if x == 0 and y > 55:
                continue
            index[(xi, yi)] = len(nodes)
            nodes.append((float(x), float(y)))
    edges = []
    for yi, y in enumerate(ys):
        for xi, x in enumerate(xs):
            if (xi, yi) not in index:
                continue
            a = index[(xi, yi)]
            if (xi + 1, yi) in index:
                edges.append((a, index[(xi + 1, yi)]))
            elif x == -256 and y > 55 and (3, yi) in index:
                edges.append((a, index[(3, yi)]))
            if (xi, yi + 1) in index:
                edges.append((a, index[(xi, yi + 1)]))
    return nodes, edges


_ROAD_NODES, _ROAD_EDGES = _road_graph()
_path_cache = {}


def find_road_path(buildings, start, goal):
    """CityQuarterView.FindRoadPath(blockAllBuildings=True) 재현."""
    key = (tuple((k, round(x), round(y), round(w), round(h))
                 for k, x, y, w, h, slot in buildings),
           tuple(round(v) for v in start),
           tuple(round(v) for v in goal))
    if key in _path_cache:
        return _path_cache[key]
    rects = [(x - w / 2 - 4, y - h / 2 - 4,
              x + w / 2 + 4, y + h / 2 + 4)
             for k, x, y, w, h, slot in buildings]

    def blocked(a, b):
        return any(_seg_rect(a, b, r) for r in rects)

    if not blocked(start, goal):
        result = [goal]
        _path_cache[key] = result
        return result
    points = list(_ROAD_NODES) + [start, goal]
    n = len(_ROAD_NODES)
    adj = [[] for _ in range(n + 2)]
    for a, b in _ROAD_EDGES:
        adj[a].append(b)
        adj[b].append(a)
    for i in range(n):
        if not blocked(start, points[i]):
            adj[n].append(i)
            adj[i].append(n)
        if not blocked(goal, points[i]):
            adj[n + 1].append(i)
            adj[i].append(n + 1)
    dist = [float("inf")] * (n + 2)
    came = [-1] * (n + 2)
    closed = [False] * (n + 2)
    dist[n] = 0.0
    while True:
        cur, best = -1, float("inf")
        for i in range(n + 2):
            if closed[i] or dist[i] == float("inf"):
                continue
            f = dist[i] + math.dist(points[i], goal)
            if f < best:
                best, cur = f, i
        if cur < 0 or cur == n + 1:
            break
        closed[cur] = True
        for nb in adj[cur]:
            g = dist[cur] + math.dist(points[cur], points[nb])
            if g < dist[nb]:
                dist[nb], came[nb] = g, cur
    if came[n + 1] < 0:
        nearest = min(range(n),
                      key=lambda i: math.dist(points[i], goal))
        result = [points[nearest]]
    else:
        chain, c = [], n + 1
        while c != n and c >= 0:
            chain.append(c)
            c = came[c]
        result = [points[c] for c in reversed(chain)]
    _path_cache[key] = result
    return result


def house_unit_tiers(detail):
    """CityQuarterView.HouseUnitRects와 같은 소/중/대 패턴."""
    units = max(3, min(12, detail))
    pattern = [2, 0, 1, 0, 1, 2, 0, 2, 1, 0, 1, 2]
    return [pattern[i % len(pattern)] for i in range(units)]


def movement_errors(city_id, buildings):
    """장수 업무 순환·시민 민가↔상가 동선이 건물 내부를
    지나는지 검사. 중심점이 건물 사각형에 들어가면 실패."""
    errors = []
    rects = [(k, (x - w / 2, y - h / 2, x + w / 2, y + h / 2))
             for k, x, y, w, h, slot in buildings]
    by_kind = {}
    for b in buildings:
        by_kind.setdefault(b[0], b)

    def check_path(label, points):
        for a, b in zip(points, points[1:]):
            for kind, rect in rects:
                if _seg_rect(a, b, rect):
                    errors.append(
                        f"{city_id} {label} crosses {kind} "
                        f"{a}->{b}")
                    return

    # 장수: 차선 7종 x 농장→상가→관청/궁전→민가 순환
    office = by_kind.get("Office") or by_kind.get("Palace")
    workplaces = [by_kind["Farm"], by_kind["Shops"], office,
                  by_kind["Houses"]]
    for lane in (-51, -34, -17, 0, 17, 34, 51):
        fronts = [(x + lane, y - h / 2 - 20)
                  for k, x, y, w, h, slot in workplaces]
        points = [fronts[0]]
        for i in range(4):
            points += find_road_path(
                buildings, fronts[i], fronts[(i + 1) % 4])
        check_path(f"officer lane{lane}", points)
    # 시민: 차선 4종 x 민가→상가 (중간점 차선 오프셋 포함)
    houses, shops = by_kind["Houses"], by_kind["Shops"]
    for lane in (-24, -8, 8, 24):
        start = (houses[1] + lane, houses[2] - houses[4] / 2 - 20)
        goal = (shops[1] + lane, shops[2] - shops[4] / 2 - 20)
        points = [start]
        for wp in find_road_path(buildings, start, goal):
            x, y = wp
            if abs(x) < 540:
                x += lane * 0.35
            if abs(y) < 250:
                y += lane * 0.2
            points.append((x, y))
        check_path(f"commoner lane{lane}", points)
    return errors


def main():
    path = os.path.join(os.path.dirname(__file__), "..",
                        "Assets", "Data", "cities.json")
    with open(path, encoding="utf-8") as f:
        data = json.load(f)
    cities = data["cities"] if isinstance(data, dict) else data
    # (개간, 상업, 치안, 훈련, 개발, 민심, 병력)
    stat_sets = [
        (0, 0, 0, 0, 0, 0, 0),
        (50, 50, 50, 50, 50, 65, 3000),
        (100, 100, 100, 100, 100, 100, 20000),
        (100, 0, 100, 0, 100, 0, 20000),
        (0, 100, 0, 100, 0, 100, 0),
    ]
    errors = []
    templates = {}
    for city in cities:
        for is_capital in (False, True):
            for stats in stat_sets:
                template, buildings = generate(city, stats, is_capital)
                templates[template] = templates.get(template, 0) + 1
                imp = max(1, min(5, city["importance"]))
                plan = patrol_plan(imp, stats[2], stats[4],
                                   is_capital)
                by_kind = {}
                for b in buildings:
                    by_kind.setdefault(b[0], b)
                office_b = by_kind.get("Office") or by_kind.get("Palace")
                res_b = by_kind["Residence"]
                if res_b[3] >= office_b[3] or res_b[4] >= office_b[4]:
                    errors.append(
                        f"{city['id']} residence {res_b[3]}x{res_b[4]} "
                        f"not smaller than office "
                        f"{office_b[3]}x{office_b[4]}")
                houses_detail = 3 + stats[4] // 12 + imp + stats[5] // 25
                if set(house_unit_tiers(houses_detail)) != {0, 1, 2}:
                    errors.append(
                        f"{city['id']} houses not mixed small/med/large")
                if sum(plan) > 6 or max(plan) > 2 or min(plan) < 1:
                    errors.append(
                        f"{city['id']} patrol plan {plan} over cap")
                win = safe_window(plan, stats[2])
                for slot, w in win.items():
                    if w < 2.2:
                        errors.append(
                            f"{city['id']} slot{slot} safe window "
                            f"{w:.1f}s < 2.2s plan={plan}")
                gate = (0.0, -192.0)
                for kind, x, y, w, h, slot in buildings:
                    if kind in ("Farm", "Shops", "Office",
                                "Palace"):
                        if not reachable(buildings, gate, (x, y)):
                            errors.append(
                                f"{city['id']} {kind} center "
                                f"unreachable stats={stats}")
                dt_ = detail_total(city, stats, is_capital)
                if not 20 <= dt_ <= 115:
                    errors.append(
                        f"{city['id']} detail total {dt_} range")
                for kind, x, y, w, h, slot in buildings:
                    if abs(x) + w / 2 > ARENA_W / 2 or \
                            abs(y) + h / 2 > ARENA_H / 2:
                        errors.append(
                            f"{city['id']} {kind} out of bounds")
                for i in range(len(buildings)):
                    for j in range(i + 1, len(buildings)):
                        a, b = buildings[i], buildings[j]
                        if abs(a[1] - b[1]) < (a[3] + b[3]) / 2 and \
                                abs(a[2] - b[2]) < (a[4] + b[4]) / 2:
                            errors.append(
                                f"{city['id']} overlap {a[0]}/{b[0]} "
                                f"stats={stats} capital={is_capital}")
    # 순찰 루프/도로 간선이 건물을 가로지르는지 검사
    def seg_rect(a, b, rect):
        minx, miny, maxx, maxy = rect
        dx, dy = b[0] - a[0], b[1] - a[1]
        t0, t1 = 0.0, 1.0
        for p, q in ((-dx, a[0] - minx), (dx, maxx - a[0]),
                     (-dy, a[1] - miny), (dy, maxy - a[1])):
            if abs(p) < 1e-9:
                if q < 0:
                    return False
            else:
                t = q / p
                if p < 0:
                    if t > t1:
                        return False
                    t0 = max(t0, t)
                else:
                    if t < t0:
                        return False
                    t1 = min(t1, t)
        return t0 < t1

    road_xs = [-545, -256, 0, 256, 545]
    road_ys = [262, 55, -95, -218]
    nodes = [(x, y) for y in road_ys for x in road_xs
             if not (x == 0 and y > 55)]
    edges = []
    for (x, y) in nodes:
        for (x2, y2) in nodes:
            if (x2 > x and y2 == y) or (y2 < y and x2 == x):
                # 인접 노드만 (관청 위 우회 포함)
                between = [n for n in nodes
                           if (n[1] == y and x < n[0] < x2) or
                           (n[0] == x and y2 < n[1] < y)]
                if not between:
                    edges.append(((x, y), (x2, y2)))
    for city in cities:
        for is_capital in (False, True):
            for stats in stat_sets:
                _, buildings = generate(city, stats, is_capital)
                rects = [(k, (x - w / 2, y - h / 2,
                              x + w / 2, y + h / 2))
                         for k, x, y, w, h, slot in buildings]
                errors += movement_errors(city["id"], buildings)
                for k, x, y, w, h, slot in buildings:
                    r = SLOT_ROUTE[slot]
                    loop = [(r[0], r[1]), (r[2], r[1])]
                    if r[3] > r[1]:
                        loop += [(r[2], r[3]), (r[0], r[3])]
                    for i in range(len(loop)):
                        a = loop[i]
                        b = loop[(i + 1) % len(loop)]
                        for bk, rect in rects:
                            if seg_rect(a, b, rect):
                                errors.append(
                                    f"{city['id']} patrol {k} "
                                    f"crosses {bk}")
                for a, b in edges:
                    for bk, rect in rects:
                        if bk in SOLID and seg_rect(a, b, rect):
                            errors.append(
                                f"{city['id']} road {a}->{b} "
                                f"crosses solid {bk}")
    print(f"cities={len(cities)} checks="
          f"{len(cities) * 2 * len(stat_sets)}")
    print("templates:", dict(sorted(templates.items())))
    if errors:
        print("FAIL", len(errors))
        for e in errors[:20]:
            print(" ", e)
        return 1
    print("OK: no overlaps, patrol caps, centers reachable, "
          "safe survey windows >= 2.2s, officer/commoner "
          "paths never cross building interiors")
    return 0


if __name__ == "__main__":
    sys.exit(main())
