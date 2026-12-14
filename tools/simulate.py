#!/usr/bin/env python3
"""ThreeDragons 밸런스 시뮬레이터.

Unity 없이 게임 규칙(GameState/TurnEngine/FactionAi/BattleResolver)을
Python으로 재현해 AI 세력끼리만 돌려 밸런스를 검증합니다.
수치는 C# 코드와 맞춰 두었으니, 한쪽을 바꾸면 다른 쪽도 바꾸세요.

사용법:
  python3 tools/simulate.py                 # 4개 시나리오 × 5시드 × 240턴
  python3 tools/simulate.py --seeds 10 --turns 240
  python3 tools/simulate.py --scenario guandu_200
  python3 tools/simulate.py --set ai_attack_ratio=1.05   # 수치 실험용
"""
import argparse
import collections
import json
import os
import random
import statistics
import sys

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")

# C# 코드와 동일한 기본 수치 (조정 시 양쪽 반영)
PARAMS = {
    "ai_attack_ratio": 1.2,    # FactionAi: 이 전력비 이상 유리할 때만 공격
    "defender_bonus": 1.25,     # BattleResolver.DefenderBonus
    "send_ratio": 2 / 3,        # 출병 병력 비율
    "income_importance": 80,   # CityState.MonthlyIncome
    "income_development": 1,
    "recovery_divisor": 30,     # TurnEngine: 월 cap/20 회복
    "develop_cost": 300,        # FactionAi.DevelopCost
    "develop_gain": 5,
    "develop_reserve": 500,     # 개발 후 남겨둘 자금
    "upkeep_per_1000": 25,      # 병력 1000당 월 유지비
    "victory_ratio": 0.8,       # GameState.VictoryCityRatio
    "ai_attacks_divisor": 20,   # 0이면 턴당 1회, N이면 도시 N개당 1회 공격
}


def load(name):
    with open(os.path.join(ROOT, "Assets", "Data", name), encoding="utf-8") as f:
        return json.load(f)


def battle_power(o):
    s = o["stats"]
    return s["leadership"] * 2 + s["might"] + s["intelligence"] // 2


def total_stats(o):
    s = o["stats"]
    return s["leadership"] + s["might"] + s["intelligence"] + s["politics"] + s["charm"]


def max_stat(o):
    return max(o["stats"].values())


def alive_in(o, year):
    if o.get("birth") and o["birth"] > year - 15:
        return False
    if o.get("death") and o["death"] < year:
        return False
    return True


class Sim:
    def __init__(self, data, scenario, params, seed):
        self.p = params
        self.rng = random.Random(seed)
        self.officers = {o["id"]: o for o in data["officers"]}
        self.officer_list = data["officers"]
        self.scenario = scenario
        self.year = scenario["year"]
        self.month = scenario.get("start_month") or 1
        self.turn = 0
        self.factions = {}
        for f in scenario["factions"]:
            self.factions[f["id"]] = {"def": f, "gold": 1000, "alive": True}
        owner = {o["city_id"]: o["faction_id"] for o in scenario["city_owners"]}
        self.cities = {}
        for c in data["cities"]:
            own = owner.get(c["id"], "Neutral")
            if own not in self.factions:
                own = "Neutral"
            dev = 30 + c["importance"] * 8
            cs = {"def": c, "owner": own, "development": dev, "troops": 0}
            cs["troops"] = self.troop_cap(cs) * 6 // 10
            self.cities[c["id"]] = cs
        self.officer_faction = {}
        self.officer_city = {}
        self.relations = {}
        self.alliances = set()
        self.attacks = 0
        self.captures = 0
        self.last_capture_turn = 0
        self.extinct_turn = {}
        self.victory = None  # (faction_id, turn)
        self._assign_officers()

    # ---------- 초기화 (GameState.AssignOfficers 재현) ----------
    def _assign_officers(self):
        source_to_faction = {}
        for f in self.scenario["factions"]:
            for src in f.get("officer_source_factions") or []:
                source_to_faction[src] = f["id"]
        overrides = {o["officer_id"]: o
                     for o in self.scenario.get("officer_overrides") or []}
        cities_by_faction = collections.defaultdict(list)
        for cs in self.cities.values():
            cities_by_faction[cs["owner"]].append(cs)
        for lst in cities_by_faction.values():
            lst.sort(key=lambda cs: -cs["def"]["importance"])

        candidates = collections.defaultdict(list)
        for o in self.officer_list:
            if not alive_in(o, self.year):
                continue
            if o["id"] in overrides:
                fid = overrides[o["id"]]["faction_id"]
            elif o.get("faction") in source_to_faction:
                fid = source_to_faction[o["faction"]]
            else:
                continue
            candidates[fid].append(o)
        included = set()
        for fid, lst in candidates.items():
            city_count = len(cities_by_faction.get(fid, []))
            limit = 10 + city_count * 10
            lst.sort(key=lambda o: -battle_power(o))
            ruler = self.factions[fid]["def"].get("ruler_officer_id") \
                if fid in self.factions else None
            taken = 0
            for o in lst:
                forced = o["id"] == ruler or o["id"] in overrides
                if not forced and taken >= limit:
                    continue
                included.add(o["id"])
                taken += 1

        round_robin = collections.Counter()
        for o in self.officer_list:
            if o["id"] not in included:
                continue
            ov = overrides.get(o["id"])
            if ov:
                faction_id, city_id = ov["faction_id"], ov.get("city_id")
            elif o.get("faction") in source_to_faction:
                faction_id, city_id = source_to_faction[o["faction"]], None
            else:
                continue
            if faction_id not in self.factions:
                continue
            if not city_id or city_id not in self.cities:
                fdef = self.factions[faction_id]["def"]
                if o["id"] == fdef.get("ruler_officer_id") and fdef.get("capital_city_id"):
                    city_id = fdef["capital_city_id"]
                else:
                    owned = cities_by_faction.get(faction_id, [])
                    if not owned:
                        continue
                    pool = min(len(owned), 6)
                    city_id = owned[round_robin[faction_id] % pool]["def"]["id"]
                    round_robin[faction_id] += 1
            self.officer_faction[o["id"]] = faction_id
            self.officer_city[o["id"]] = city_id

    # ---------- 조회 ----------
    def troop_cap(self, cs):
        return cs["def"]["importance"] * 3000 + cs["development"] * 30

    def monthly_income(self, cs):
        return (cs["def"]["importance"] * self.p["income_importance"]
                + cs["development"] * self.p["income_development"])

    def cities_of(self, fid):
        lst = [cs for cs in self.cities.values() if cs["owner"] == fid]
        lst.sort(key=lambda cs: -cs["def"]["importance"])
        return lst

    def best_officer_in(self, city_id, fid):
        best = None
        for oid, cid in self.officer_city.items():
            if cid != city_id or self.officer_faction.get(oid) != fid:
                continue
            o = self.officers[oid]
            if best is None or battle_power(o) > battle_power(best):
                best = o
        return best

    def pair_key(self, a, b):
        return (a, b) if a < b else (b, a)

    def relation(self, a, b):
        return self.relations.get(self.pair_key(a, b), 0)

    def add_relation(self, a, b, delta):
        if a == b or "Neutral" in (a, b):
            return
        k = self.pair_key(a, b)
        self.relations[k] = max(-100, min(100, self.relations.get(k, 0) + delta))

    def allied(self, a, b):
        return a != b and self.pair_key(a, b) in self.alliances

    # ---------- 전투 (BattleResolver 재현) ----------
    def officer_factor(self, o):
        return 0.6 if o is None else 0.6 + battle_power(o) / 250.0

    def effective_power(self, officer, troops, defender):
        p = troops * self.officer_factor(officer)
        return p * self.p["defender_bonus"] if defender else p

    def resolve_battle(self, atk_officer, atk_troops, def_officer, def_troops):
        atk = self.effective_power(atk_officer, atk_troops, False) \
            * (0.85 + self.rng.random() * 0.3)
        dfn = self.effective_power(def_officer, def_troops, True) \
            * (0.85 + self.rng.random() * 0.3)
        if atk > dfn:
            loss_rate = min(0.7, dfn / max(1.0, atk) * 0.6)
            losses = int(atk_troops * loss_rate)
            return True, max(1, atk_troops - losses), 0
        loss_rate = min(0.8, atk / max(1.0, dfn) * 0.7)
        atk_remaining = max(0, atk_troops - int(atk_troops * loss_rate))
        def_losses = int(def_troops * min(0.6, atk / max(1.0, dfn) * 0.5))
        return False, atk_remaining, max(1, def_troops - def_losses)

    # ---------- 이동/공격 (GameState.OrderMove 재현) ----------
    def order_move(self, fid, from_id, to_id, troops):
        frm, to = self.cities[from_id], self.cities[to_id]
        if frm["owner"] != fid:
            return
        if to_id not in [c["to"] for c in frm["def"].get("connections") or []]:
            return
        troops = min(troops, frm["troops"])
        if troops <= 0:
            return
        attacker = self.best_officer_in(from_id, fid)
        frm["troops"] -= troops
        if to["owner"] == fid:
            to["troops"] += troops
            if attacker:
                self.officer_city[attacker["id"]] = to_id
            return
        defender_faction = to["owner"]
        if self.allied(fid, defender_faction):
            frm["troops"] += troops
            return
        if defender_faction != "Neutral":
            self.add_relation(fid, defender_faction, -20)
        defender = self.best_officer_in(to_id, defender_faction)
        self.attacks += 1
        won, atk_remaining, def_remaining = self.resolve_battle(
            attacker, troops, defender, to["troops"])
        if won:
            self.captures += 1
            self.last_capture_turn = self.turn
            to["owner"] = fid
            to["troops"] = atk_remaining
            to["development"] = max(10, to["development"] - 10)
            if attacker:
                self.officer_city[attacker["id"]] = to_id
            self._retreat(to_id, defender_faction)
        else:
            to["troops"] = def_remaining
            frm["troops"] += atk_remaining
        self._update_alive()

    def _retreat(self, city_id, fid):
        retreat_to = None
        for conn in self.cities[city_id]["def"].get("connections") or []:
            if self.cities[conn["to"]]["owner"] == fid:
                retreat_to = conn["to"]
                break
        for oid in [o for o, c in self.officer_city.items()
                    if c == city_id and self.officer_faction.get(o) == fid]:
            if retreat_to:
                self.officer_city[oid] = retreat_to
            else:
                del self.officer_city[oid]
                del self.officer_faction[oid]

    def _update_alive(self):
        for fid, f in self.factions.items():
            if fid == "Neutral":
                continue
            alive = len(self.cities_of(fid)) > 0
            if f["alive"] and not alive and fid not in self.extinct_turn:
                self.extinct_turn[fid] = self.turn
            f["alive"] = alive

    # ---------- 등용/외교 (GameState 재현) ----------
    def free_officers(self):
        lst = [o for o in self.officer_list
               if o["id"] not in self.officer_faction and alive_in(o, self.year)]
        lst.sort(key=lambda o: -total_stats(o))
        return lst

    def try_recruit(self, fid, officer):
        f = self.factions[fid]
        cost = 200 + max_stat(officer) * 5
        if f["gold"] < cost:
            return
        f["gold"] -= cost
        ruler_charm = 50
        ruler_id = f["def"].get("ruler_officer_id")
        if ruler_id and ruler_id in self.officers:
            ruler_charm = self.officers[ruler_id]["stats"]["charm"]
        chance = 25 + ruler_charm // 2 - max_stat(officer) // 3 + cost // 50
        chance = max(5, min(90, chance))
        if self.rng.randrange(100) < chance:
            city_id = f["def"].get("capital_city_id")
            if (not city_id or city_id not in self.cities
                    or self.cities[city_id]["owner"] != fid):
                mine = self.cities_of(fid)
                if not mine:
                    return
                city_id = mine[0]["def"]["id"]
            self.officer_faction[officer["id"]] = fid
            self.officer_city[officer["id"]] = city_id

    def propose_alliance(self, a, b):
        if self.allied(a, b) or not self.factions[b]["alive"]:
            return
        rel = self.relation(a, b)
        if rel < 40:
            return
        chance = 30 + rel // 2 + (len(self.cities_of(a)) - len(self.cities_of(b))) * 2
        chance = max(10, min(95, chance))
        if self.rng.randrange(100) < chance:
            self.alliances.add(self.pair_key(a, b))
        else:
            self.add_relation(a, b, -5)

    # ---------- AI (FactionAi 재현) ----------
    def ai_turn(self, fid):
        f = self.factions[fid]
        if not f["alive"] or fid == "Neutral":
            return
        mine = self.cities_of(fid)
        if not mine:
            return
        mine.sort(key=lambda cs: cs["development"])
        for cs in mine:
            if f["gold"] < self.p["develop_cost"] + self.p["develop_reserve"]:
                break
            if cs["development"] >= 90:
                continue
            f["gold"] -= self.p["develop_cost"]
            cs["development"] = min(100, cs["development"] + self.p["develop_gain"])

        if f["gold"] > 1500 and self.rng.randrange(100) < 30:
            free = self.free_officers()
            if free:
                self.try_recruit(fid, free[self.rng.randrange(min(30, len(free)))])

        if self.rng.randrange(100) < 15:
            for other in self.factions:
                if other in (fid, "Neutral") or not self.factions[other]["alive"]:
                    continue
                if self.relation(fid, other) >= 50 and not self.allied(fid, other):
                    self.propose_alliance(fid, other)
                    break

        max_attacks = 1
        if self.p["ai_attacks_divisor"]:
            max_attacks = max(1, len(self.cities_of(fid))
                              // int(self.p["ai_attacks_divisor"]))
        for _ in range(max_attacks):
            if not self._ai_attack_once(fid):
                break

    def _ai_attack_once(self, fid):
        best_from = best_to = None
        best_ratio = self.p["ai_attack_ratio"]
        for frm in self.cities_of(fid):
            if frm["troops"] < 2500:
                continue
            atk_officer = self.best_officer_in(frm["def"]["id"], fid)
            if atk_officer is None:
                continue
            send = int(frm["troops"] * self.p["send_ratio"])
            atk_power = self.effective_power(atk_officer, send, False)
            for conn in frm["def"].get("connections") or []:
                to = self.cities[conn["to"]]
                if to["owner"] == fid or self.allied(fid, to["owner"]):
                    continue
                penalty = 1.3 if self.relation(fid, to["owner"]) >= 40 else 1.0
                def_officer = self.best_officer_in(to["def"]["id"], to["owner"])
                def_power = self.effective_power(def_officer, to["troops"], True)
                ratio = atk_power / max(1.0, def_power)
                if to["owner"] == "Neutral":
                    ratio *= 1.1
                if ratio > best_ratio * penalty:
                    best_ratio = ratio
                    best_from, best_to = frm["def"]["id"], to["def"]["id"]
        if best_from:
            send = int(self.cities[best_from]["troops"] * self.p["send_ratio"])
            self.order_move(fid, best_from, best_to, send)
            return True
        return False

    # ---------- 턴 (TurnEngine 재현, 전 세력 AI) ----------
    def end_turn(self):
        for fid in self.factions:
            if fid != "Neutral":
                self.ai_turn(fid)
        for cs in self.cities.values():
            owner = self.factions[cs["owner"]]
            upkeep = cs["troops"] * int(self.p["upkeep_per_1000"]) // 1000
            owner["gold"] = max(0, owner["gold"] + self.monthly_income(cs) - upkeep)
            cap = self.troop_cap(cs)
            if cs["troops"] < cap:
                recover = max(100, cap // int(self.p["recovery_divisor"]))
                cs["troops"] = min(cap, cs["troops"] + recover)
            elif cs["troops"] > cap:
                cs["troops"] = max(cap, cs["troops"] - cs["troops"] // 20)
        self.month += 1
        if self.month > 12:
            self.month = 1
            self.year += 1
        self.turn += 1
        self._update_alive()
        total = len(self.cities)
        for fid in self.factions:
            if fid == "Neutral":
                continue
            if len(self.cities_of(fid)) >= total * self.p["victory_ratio"]:
                self.victory = (fid, self.turn)
                break

    def snapshot(self):
        return {fid: len(self.cities_of(fid)) for fid in self.factions}


def run_scenario(data, scenario, params, seeds, turns):
    runs = []
    for seed in seeds:
        sim = Sim(data, scenario, params, seed)
        history = {0: sim.snapshot()}
        for t in range(1, turns + 1):
            sim.end_turn()
            if t % 60 == 0 or t == turns:
                history[t] = sim.snapshot()
            if sim.victory:
                history[sim.turn] = sim.snapshot()
                break
        runs.append({
            "seed": seed,
            "history": history,
            "final": sim.snapshot(),
            "gold": {fid: f["gold"] for fid, f in sim.factions.items()
                     if fid != "Neutral"},
            "extinct": dict(sim.extinct_turn),
            "victory": sim.victory,
            "attacks": sim.attacks,
            "captures": sim.captures,
            "last_capture_turn": sim.last_capture_turn,
            "turns_run": sim.turn,
        })
    return runs


def report(scenario, runs, turns):
    fids = [f["id"] for f in scenario["factions"]]
    names = {f["id"]: f["name_ko"] for f in scenario["factions"]}
    print(f"\n=== {scenario['year']}년 {scenario['name_ko']} "
          f"({len(runs)}시드 × 최대 {turns}턴) ===")
    checkpoints = sorted({t for r in runs for t in r["history"]})
    header = "세력".ljust(10) + "".join(f"{t:>8}턴" for t in checkpoints) \
        + "   최종자금(평균)"
    print(header)
    for fid in fids:
        row = names[fid].ljust(10)
        for t in checkpoints:
            vals = [r["history"][t][fid] for r in runs if t in r["history"]]
            row += f"{statistics.mean(vals):8.1f}" if vals else "       -"
        golds = [r["gold"][fid] for r in runs if fid in r["gold"]]
        row += f"   {statistics.mean(golds):,.0f}" if golds else ""
        print(row)
    for fid in fids:
        if fid == "Neutral":
            continue
        ext = [r["extinct"][fid] for r in runs if fid in r["extinct"]]
        if ext:
            print(f"  멸망 {names[fid]}: {len(ext)}/{len(runs)}회, "
                  f"평균 {statistics.mean(ext):.0f}턴")
    vic = [r["victory"] for r in runs if r["victory"]]
    if vic:
        print("  승리(80%) 도달: " + ", ".join(
            f"{names[f]} {t}턴" for f, t in vic))
    else:
        print("  승리(80%) 도달: 없음")
    print(f"  공격 평균 {statistics.mean(r['attacks'] for r in runs):.0f}회, "
          f"점령 평균 {statistics.mean(r['captures'] for r in runs):.0f}회, "
          f"마지막 점령 평균 {statistics.mean(r['last_capture_turn'] for r in runs):.0f}턴")
    max_gold = max(max(r["gold"].values()) for r in runs)
    print(f"  최대 보유 자금: {max_gold:,}")


def main():
    ap = argparse.ArgumentParser(description="ThreeDragons 밸런스 시뮬레이터")
    ap.add_argument("--seeds", type=int, default=5)
    ap.add_argument("--turns", type=int, default=240)
    ap.add_argument("--scenario", help="특정 시나리오 id만 실행")
    ap.add_argument("--set", action="append", default=[],
                    help="수치 실험용 key=value (예: ai_attack_ratio=1.05)")
    args = ap.parse_args()

    params = dict(PARAMS)
    for item in args.set:
        key, _, value = item.partition("=")
        if key not in params:
            sys.exit(f"알 수 없는 수치: {key} (가능: {', '.join(params)})")
        params[key] = float(value)
    changed = {k: v for k, v in params.items() if v != PARAMS[k]}
    if changed:
        print("실험 수치:", changed)

    data = {
        "officers": load("officers.json")["officers"],
        "cities": load("cities.json")["cities"],
    }
    scenarios = load("scenarios.json")["scenarios"]
    if args.scenario:
        scenarios = [s for s in scenarios if s["id"] == args.scenario]
        if not scenarios:
            sys.exit(f"시나리오 없음: {args.scenario}")
    for scenario in scenarios:
        runs = run_scenario(data, scenario, params,
                            range(1, args.seeds + 1), args.turns)
        report(scenario, runs, args.turns)


if __name__ == "__main__":
    main()
