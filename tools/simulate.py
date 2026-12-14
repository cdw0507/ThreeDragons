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
    "prisoner_capture_rate": 40,  # 점령 시 수비 장수 포로 확률(%)
    "command_reserve": 1500,     # 도시 명령 후 남겨둘 자금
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


def skill_of(data, o):
    """GameData.SkillOf 재현: 고유 배정 우선, 없으면 능력치 기반 일반 특기."""
    if o is None:
        return None
    sid = data["skill_assignments"].get(o["id"])
    if sid:
        return data["skills"].get(sid)
    s = o["stats"]
    threshold = data["skill_generic"].get("stat_threshold", 85)
    generic, best = None, threshold - 1
    for stat, gid in [("leadership", "commander"), ("might", "brave"),
                      ("intelligence", "strategist"), ("politics", "administrator"),
                      ("charm", "charismatic")]:
        if s[stat] > best:
            best, generic = s[stat], gid
    if generic is None and total_stats(o) >= \
            data["skill_generic"].get("loyal_total_threshold", 350):
        generic = "loyal"
    return data["skills"].get(generic) if generic else None


def skill_effects(data, o):
    sk = skill_of(data, o)
    return sk["effects"] if sk else {}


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
        self.data = data
        self.officers = {o["id"]: o for o in data["officers"]}
        self.officer_list = data["officers"]
        self.scenario = scenario
        self.year = scenario["year"]
        self.month = scenario.get("start_month") or 1
        self.turn = 0
        self.factions = {}
        for f in scenario["factions"]:
            self.factions[f["id"]] = {"def": f, "gold": 1000, "alive": True,
                                      "ruler": f.get("ruler_officer_id")}
        owner = {o["city_id"]: o["faction_id"] for o in scenario["city_owners"]}
        self.cities = {}
        for c in data["cities"]:
            own = owner.get(c["id"], "Neutral")
            if own not in self.factions:
                own = "Neutral"
            dev = 30 + c["importance"] * 8
            cs = {"def": c, "owner": own, "development": dev, "troops": 0,
                  "morale": 55 + c["importance"] * 4, "last_command_turn": -1}
            cs["troops"] = self.troop_cap(cs) * 6 // 10
            self.cities[c["id"]] = cs
        self.officer_faction = {}
        self.officer_city = {}
        self.loyalty = {}
        self.last_active = {}
        self.dead = set()
        self.prisoner_of = {}
        self.prisoner_origin = {}
        self.deaths = 0
        self.defections = 0
        self.prisoners_taken = 0
        self.successions = 0
        self.relations = {}
        self.alliances = set()
        self.attacks = 0
        self.captures = 0
        self.last_capture_turn = 0
        self.extinct_turn = {}
        self.victory = None  # (faction_id, turn)
        self.fired_events = set()
        self.events_fired = 0
        self._assign_officers()
        self.check_events()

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
            self.loyalty[o["id"]] = 100 if o["id"] == \
                self.factions[faction_id]["ruler"] else 65 + total_stats(o) % 20
            self.last_active[o["id"]] = 0

    # ---------- 조회 ----------
    def troop_cap(self, cs):
        return cs["def"]["importance"] * 3000 + cs["development"] * 30

    def monthly_income(self, cs):
        base = (cs["def"]["importance"] * self.p["income_importance"]
                + cs["development"] * self.p["income_development"])
        income = base * (40 + cs["morale"]) // 110  # 민심 보정 (GameState.EffectiveIncome)
        # 특기 income_pct: 배치된 소유 세력 장수 중 최고값 (GameState.CityIncomeMultiplier)
        best = 0
        for oid, cid in self.officer_city.items():
            if cid != cs["def"]["id"] or self.officer_faction.get(oid) != cs["owner"]:
                continue
            best = max(best, skill_effects(self.data, self.officers[oid]).get("income_pct", 0))
        return income * (100 + best) // 100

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

    def add_loyalty(self, oid, delta):
        fid = self.officer_faction.get(oid)
        if fid is None:
            return
        if self.factions[fid]["ruler"] == oid:
            self.loyalty[oid] = 100
            return
        self.loyalty[oid] = max(0, min(100, self.loyalty.get(oid, 0) + delta))

    def ruler_of(self, fid):
        rid = self.factions[fid]["ruler"] if fid in self.factions else None
        return self.officers.get(rid) if rid else None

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
        eff = skill_effects(self.data, officer)
        pct = eff.get("defense_pct", 0) if defender else eff.get("attack_pct", 0)
        p = troops * self.officer_factor(officer) * (1 + pct / 100.0)
        return p * self.p["defender_bonus"] if defender else p

    def resolve_battle(self, atk_officer, atk_troops, def_officer, def_troops):
        atk = self.effective_power(atk_officer, atk_troops, False) \
            * (0.85 + self.rng.random() * 0.3)
        dfn = self.effective_power(def_officer, def_troops, True) \
            * (0.85 + self.rng.random() * 0.3)
        atk_loss_red = skill_effects(self.data, atk_officer).get("loss_reduction_pct", 0)
        def_loss_red = skill_effects(self.data, def_officer).get("loss_reduction_pct", 0)
        if atk > dfn:
            loss_rate = min(0.7, dfn / max(1.0, atk) * 0.6) * (1 - atk_loss_red / 100.0)
            losses = int(atk_troops * loss_rate)
            return True, max(1, atk_troops - losses), 0
        loss_rate = min(0.8, atk / max(1.0, dfn) * 0.7) * (1 - atk_loss_red / 100.0)
        atk_remaining = max(0, atk_troops - int(atk_troops * loss_rate))
        def_losses = int(def_troops * min(0.6, atk / max(1.0, dfn) * 0.5)
                         * (1 - def_loss_red / 100.0))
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
                self.last_active[attacker["id"]] = self.turn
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
            to["morale"] = max(10, to["morale"] - 20)
            if attacker:
                self.officer_city[attacker["id"]] = to_id
                self.last_active[attacker["id"]] = self.turn
                self.add_loyalty(attacker["id"], 3)
            self._handle_captured(to_id, defender_faction, fid)
        else:
            to["troops"] = def_remaining
            frm["troops"] += atk_remaining
            if attacker:
                self.last_active[attacker["id"]] = self.turn
                self.add_loyalty(attacker["id"], -3)
            if defender:
                self.add_loyalty(defender["id"], 2)
        self._update_alive()

    def _handle_captured(self, city_id, defender_faction, captor):
        retreat_to = None
        for conn in self.cities[city_id]["def"].get("connections") or []:
            if self.cities[conn["to"]]["owner"] == defender_faction:
                retreat_to = conn["to"]
                break
        for oid in [o for o, c in self.officer_city.items()
                    if c == city_id and self.officer_faction.get(o) == defender_faction]:
            del self.officer_city[oid]
            del self.officer_faction[oid]
            self.loyalty.pop(oid, None)
            capture_chance = self.p["prisoner_capture_rate"] - \
                skill_effects(self.data, self.officers[oid]).get("capture_avoid", 0)
            if self.rng.randrange(100) < max(0, capture_chance):
                self.prisoners_taken += 1
                self.prisoner_of[oid] = captor
                self.prisoner_origin[oid] = defender_faction
                self._decide_prisoner_ai(oid)
                if (defender_faction in self.factions
                        and self.factions[defender_faction]["ruler"] == oid):
                    self._choose_successor(defender_faction)
            elif retreat_to:
                self.officer_faction[oid] = defender_faction
                self.officer_city[oid] = retreat_to
                self.loyalty[oid] = 60
                self.last_active[oid] = self.turn

    def _prisoner_recruit_chance(self, captor, officer):
        ruler = self.ruler_of(captor)
        charm = ruler["stats"]["charm"] if ruler else 50
        origin = self.prisoner_origin.get(officer["id"])
        bonus = 10 if origin in self.factions and not self.factions[origin]["alive"] else 0
        chance = 15 + charm // 2 - max_stat(officer) // 3 + bonus
        chance += skill_effects(self.data, ruler).get("recruit_bonus", 0)
        chance -= skill_effects(self.data, officer).get("recruit_resist", 0)
        return max(5, min(85, chance))

    def _join_faction(self, oid, fid, loyalty):
        city_id = self.factions[fid]["def"].get("capital_city_id")
        if (not city_id or city_id not in self.cities
                or self.cities[city_id]["owner"] != fid):
            mine = self.cities_of(fid)
            if not mine:
                return
            city_id = mine[0]["def"]["id"]
        self.officer_faction[oid] = fid
        self.officer_city[oid] = city_id
        self.loyalty[oid] = loyalty
        self.last_active[oid] = self.turn

    def _decide_prisoner_ai(self, oid):
        captor = self.prisoner_of.pop(oid, None)
        self.prisoner_origin.pop(oid, None)
        if captor is None:
            return
        if self.rng.randrange(100) < self._prisoner_recruit_chance(captor, self.officers[oid]):
            self._join_faction(oid, captor, 45)

    def _choose_successor(self, fid):
        self.successions += 1
        best, best_score = None, -1
        for oid, ofid in self.officer_faction.items():
            if ofid != fid:
                continue
            st = self.officers[oid]["stats"]
            score = st["charm"] * 2 + st["leadership"] + st["politics"]
            if score > best_score:
                best, best_score = oid, score
        if best is None:
            free = self.free_officers()
            if free and self.cities_of(fid):
                best = free[0]["id"]
                self._join_faction(best, fid, 100)
        if best is None:
            self.factions[fid]["ruler"] = None
            for cs in self.cities.values():
                if cs["owner"] == fid:
                    cs["owner"] = "Neutral"
                    cs["morale"] = max(10, cs["morale"] - 10)
            self._update_alive()
            return
        self.factions[fid]["ruler"] = best
        self.loyalty[best] = 100
        self.last_active[best] = self.turn
        for oid, ofid in list(self.officer_faction.items()):
            if ofid == fid and oid != best:
                self.add_loyalty(oid, -5)

    def _update_alive(self):
        for fid, f in self.factions.items():
            if fid == "Neutral":
                continue
            alive = len(self.cities_of(fid)) > 0
            if f["alive"] and not alive:
                if fid not in self.extinct_turn:
                    self.extinct_turn[fid] = self.turn
                for oid in [o for o, x in self.officer_faction.items() if x == fid]:
                    del self.officer_faction[oid]
                    self.officer_city.pop(oid, None)
                    self.loyalty.pop(oid, None)
                for oid in [o for o, x in self.prisoner_of.items() if x == fid]:
                    del self.prisoner_of[oid]
                    self.prisoner_origin.pop(oid, None)
            f["alive"] = alive

    # ---------- 등용/외교 (GameState 재현) ----------
    def free_officers(self):
        lst = [o for o in self.officer_list
               if o["id"] not in self.officer_faction
               and o["id"] not in self.dead
               and o["id"] not in self.prisoner_of
               and alive_in(o, self.year)]
        lst.sort(key=lambda o: -total_stats(o))
        return lst

    def try_recruit(self, fid, officer):
        f = self.factions[fid]
        cost = 200 + max_stat(officer) * 5
        if f["gold"] < cost:
            return
        f["gold"] -= cost
        ruler = self.ruler_of(fid)
        ruler_charm = ruler["stats"]["charm"] if ruler else 50
        chance = 25 + ruler_charm // 2 - max_stat(officer) // 3 + cost // 50
        chance += skill_effects(self.data, ruler).get("recruit_bonus", 0)
        chance -= skill_effects(self.data, officer).get("recruit_resist", 0)
        chance = max(5, min(90, chance))
        if self.rng.randrange(100) < chance:
            if not self.cities_of(fid):
                return
            self._join_faction(officer["id"], fid, 60)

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

    # ---------- 도시 명령/충성도/사망 (GameState 재현) ----------
    COMMAND_COST = {"develop": 300, "conscript": 300, "search": 300, "pacify": 200}
    COMMAND_STAT = {"develop": "politics", "conscript": "leadership",
                    "search": "intelligence", "pacify": "charm"}

    def best_officer_for_command(self, city_id, fid, command):
        stat = self.COMMAND_STAT[command]
        best, best_val = None, -1
        for oid, cid in self.officer_city.items():
            if cid != city_id or self.officer_faction.get(oid) != fid:
                continue
            o = self.officers[oid]
            if o["stats"][stat] > best_val:
                best, best_val = o, o["stats"][stat]
        return best

    def execute_city_command(self, fid, city_id, command):
        f = self.factions[fid]
        cs = self.cities[city_id]
        if not f["alive"] or cs["owner"] != fid:
            return False
        if cs["last_command_turn"] == self.turn:
            return False
        cost = self.COMMAND_COST[command]
        if f["gold"] < cost:
            return False
        f["gold"] -= cost
        cs["last_command_turn"] = self.turn
        executor = self.best_officer_for_command(city_id, fid, command)
        stat = executor["stats"][self.COMMAND_STAT[command]] if executor else 40
        exec_eff = skill_effects(self.data, executor)
        if executor:
            self.last_active[executor["id"]] = self.turn
            self.add_loyalty(executor["id"], 1)
        if command == "develop":
            cs["development"] = min(100, cs["development"] + 3 + stat // 20
                                    + exec_eff.get("develop_bonus", 0))
            cs["morale"] = min(100, cs["morale"] + 2)
        elif command == "conscript":
            cap = self.troop_cap(cs) * 13 // 10
            gain = (300 + stat * 8) * (100 + exec_eff.get("conscript_pct", 0)) // 100
            cs["troops"] = min(cap, cs["troops"] + gain)
            cs["morale"] = max(5, cs["morale"] - 3)
        elif command == "pacify":
            cs["morale"] = min(100, cs["morale"] + 8 + stat // 10
                               + exec_eff.get("pacify_bonus", 0))
        else:  # search
            free = self.free_officers()
            if free and self.rng.randrange(100) < 30 + stat // 3 + exec_eff.get("search_bonus", 0):
                found = free[self.rng.randrange(min(50, len(free)))]
                ruler = self.ruler_of(fid)
                charm = ruler["stats"]["charm"] if ruler else 50
                chance = max(5, min(90, 25 + charm // 2 - max_stat(found) // 3
                                    + skill_effects(self.data, ruler).get("recruit_bonus", 0)
                                    - skill_effects(self.data, found).get("recruit_resist", 0))) + 10
                if self.rng.randrange(100) < chance:
                    self.officer_faction[found["id"]] = fid
                    self.officer_city[found["id"]] = city_id
                    self.loyalty[found["id"]] = 55
                    self.last_active[found["id"]] = self.turn
        return True

    def reward_officer(self, fid, oid):
        f = self.factions[fid]
        if f["gold"] < 200 or self.officer_faction.get(oid) != fid:
            return False
        f["gold"] -= 200
        self.add_loyalty(oid, 12)
        self.last_active[oid] = self.turn
        return True

    def process_monthly_loyalty(self):
        for oid in list(self.officer_faction.keys()):
            fid = self.officer_faction[oid]
            f = self.factions[fid]
            if f["ruler"] == oid:
                self.loyalty[oid] = 100
                continue
            loyalty = self.loyalty.get(oid, 0)
            if loyalty < 70:
                loyalty += 1
            elif loyalty > 90:
                loyalty -= 1
            cs = self.cities.get(self.officer_city.get(oid, ""))
            if cs and cs["morale"] < 40:
                loyalty -= 1
            if f["gold"] <= 0:
                loyalty -= 2
            if self.turn - self.last_active.get(oid, 0) > 24:
                loyalty -= 1
            loyalty += skill_effects(self.data, self.officers[oid]).get("loyalty_drift", 0)
            loyalty += skill_effects(self.data, self.ruler_of(fid)).get("faction_loyalty_drift", 0)
            loyalty = max(0, min(100, loyalty))
            self.loyalty[oid] = loyalty
            if loyalty < 35 and self.rng.randrange(100) < 35 - loyalty:
                del self.officer_faction[oid]
                self.officer_city.pop(oid, None)
                self.loyalty.pop(oid, None)
                self.defections += 1

    def process_deaths(self):
        for o in self.officer_list:
            oid = o["id"]
            if oid in self.dead:
                continue
            died = False
            if o.get("death") and o["death"] < self.year:
                died = True
            elif not o.get("death") and o.get("birth") and self.year - o["birth"] >= 80:
                chance = min(60, (self.year - o["birth"] - 75) * 3)
                died = self.rng.randrange(100) < chance
            if not died:
                continue
            self.dead.add(oid)
            fid = self.officer_faction.pop(oid, None)
            self.officer_city.pop(oid, None)
            self.loyalty.pop(oid, None)
            was_prisoner = self.prisoner_of.pop(oid, None) is not None
            self.prisoner_origin.pop(oid, None)
            if fid is None and not was_prisoner:
                continue
            self.deaths += 1
            if fid and self.factions[fid]["ruler"] == oid:
                self._choose_successor(fid)
        self._update_alive()

    # ---------- AI (FactionAi 재현) ----------
    def ai_turn(self, fid):
        f = self.factions[fid]
        if not f["alive"] or fid == "Neutral":
            return
        mine = self.cities_of(fid)
        if not mine:
            return
        max_commands = max(2, len(mine) // 4)
        officer_count = sum(1 for x in self.officer_faction.values() if x == fid)
        mine.sort(key=lambda cs: cs["development"])
        commands = 0
        for cs in mine:
            if commands >= max_commands:
                break
            border = any(self.cities[c["to"]]["owner"] != fid
                         for c in cs["def"].get("connections") or [])
            if cs["morale"] < 45:
                command = "pacify"
            elif border and cs["troops"] < self.troop_cap(cs) * 55 // 100:
                command = "conscript"
            elif cs["development"] < 85:
                command = "develop"
            elif officer_count < len(mine) * 3 and self.rng.randrange(100) < 25:
                command = "search"
            else:
                continue
            if f["gold"] < self.COMMAND_COST[command] + self.p["command_reserve"]:
                break
            if self.execute_city_command(fid, cs["def"]["id"], command):
                commands += 1

        if f["gold"] > 1000:
            rewarded = 0
            for oid in list(self.officer_faction.keys()):
                if rewarded >= 2:
                    break
                if self.officer_faction[oid] != fid:
                    continue
                if f["ruler"] == oid:
                    continue
                if self.loyalty.get(oid, 0) < 45 and self.reward_officer(fid, oid):
                    rewarded += 1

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
            if cs["morale"] < 60:
                cs["morale"] += 1
            elif cs["morale"] > 60:
                cs["morale"] -= 1
            cap = self.troop_cap(cs)
            if cs["troops"] < cap:
                recover = max(100, cap // int(self.p["recovery_divisor"]))
                if cs["morale"] < 30:
                    recover //= 2
                cs["troops"] = min(cap, cs["troops"] + recover)
            elif cs["troops"] > cap:
                cs["troops"] = max(cap, cs["troops"] - cs["troops"] // 20)
        self.process_monthly_loyalty()
        self.month += 1
        if self.month > 12:
            self.month = 1
            self.year += 1
            self.process_deaths()
        self.turn += 1
        self.check_events()
        self._update_alive()
        total = len(self.cities)
        for fid in self.factions:
            if fid == "Neutral":
                continue
            if len(self.cities_of(fid)) >= total * self.p["victory_ratio"]:
                self.victory = (fid, self.turn)
                break


    # ---------- 역사 이벤트 (EventEngine 재현) ----------
    EVENT_ALIASES = {
        "Wei": ["Wei", "CaoCao"], "CaoCao": ["CaoCao", "Wei"],
        "Shu": ["Shu", "LiuBei"], "LiuBei": ["LiuBei", "Shu"],
        "Wu": ["Wu", "SunQuan", "SunCe", "SunJian"],
        "SunQuan": ["SunQuan", "Wu", "SunCe", "SunJian"],
        "SunCe": ["SunCe", "SunQuan", "Wu", "SunJian"],
        "SunJian": ["SunJian", "SunCe", "SunQuan", "Wu"],
    }

    def _resolve_faction(self, fid):
        if not fid:
            return None
        if fid in self.factions:
            return fid
        for cand in self.EVENT_ALIASES.get(fid, []):
            if cand in self.factions:
                return cand
        return None

    def check_events(self):
        start = self.scenario["year"] * 12 + (self.scenario.get("start_month") or 1)
        now = self.year * 12 + self.month
        for e in self.data.get("events", []):
            if e["id"] in self.fired_events:
                continue
            when = e["year"] * 12 + (e.get("month") or 1)
            if when < start or when > now:
                continue
            self.fired_events.add(e["id"])
            ok = True
            for fid in e.get("required_faction_ids", []):
                r = self._resolve_faction(fid)
                if r is None or not self.factions[r]["alive"]:
                    ok = False
            for oid in e.get("required_officer_ids", []):
                if oid in self.dead:
                    ok = False
            if ok:
                self.events_fired += 1
                self._apply_event(e)

    def _apply_event(self, e):
        actor = None
        for fid in e.get("related_faction_ids", []):
            r = self._resolve_faction(fid)
            if r and self.factions[r]["alive"]:
                actor = r
                break
        self._apply_effects(e.get("effects", []), actor)
        choices = e.get("choices") or []
        if choices:  # AI끼리라 무작위 선택 (C# 자동 적용과 동일)
            self._apply_effects(self.rng.choice(choices).get("effects", []), actor)

    def _apply_effects(self, effects, actor):
        for ef in effects:
            fid = actor if ef.get("faction_id") == "player" else \
                self._resolve_faction(ef.get("faction_id"))
            amount = ef.get("amount", 0)
            kind = ef["type"]
            if kind == "gold" and fid and self.factions[fid]["alive"]:
                self.factions[fid]["gold"] = max(
                    0, self.factions[fid]["gold"] + amount)
            elif kind == "troops":
                cs = self.cities.get(ef.get("city_id") or "")
                if cs is None and fid:
                    mine = self.cities_of(fid)
                    cs = mine[0] if mine else None
                if cs is not None:
                    cs["troops"] = max(0, cs["troops"] + amount)
            elif kind in ("morale", "development"):
                if ef.get("city_id") in self.cities:
                    targets = [self.cities[ef["city_id"]]]
                elif fid:
                    targets = self.cities_of(fid)
                else:
                    targets = []
                for cs in targets:
                    cs[kind] = max(0, min(100, cs[kind] + amount))
            elif kind == "loyalty":
                if ef.get("officer_id"):
                    self.add_loyalty(ef["officer_id"], amount)
                elif fid:
                    for oid, ofid in list(self.officer_faction.items()):
                        if ofid == fid:
                            self.add_loyalty(oid, amount)
            elif kind == "relation":
                target = actor if ef.get("target_faction_id") == "player" else \
                    self._resolve_faction(ef.get("target_faction_id"))
                if fid and target:
                    self.add_relation(fid, target, amount)
            elif kind == "alliance":
                target = actor if ef.get("target_faction_id") == "player" else \
                    self._resolve_faction(ef.get("target_faction_id"))
                if fid and target and self.factions[fid]["alive"] \
                        and self.factions[target]["alive"]:
                    self.alliances.add(self.pair_key(fid, target))
            elif kind == "join_officer":
                oid = ef.get("officer_id")
                if fid and self.factions[fid]["alive"] and oid \
                        and oid not in self.dead \
                        and oid not in self.prisoner_of:
                    current = self.officer_faction.get(oid)
                    if current == fid:
                        self.add_loyalty(oid, 10)
                    elif current is None:
                        self._join_faction(oid, fid, 80)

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
            "deaths": sim.deaths,
            "defections": sim.defections,
            "prisoners": sim.prisoners_taken,
            "successions": sim.successions,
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
    print(f"  장수 사망 평균 {statistics.mean(r['deaths'] for r in runs):.0f}명, "
          f"이반 평균 {statistics.mean(r['defections'] for r in runs):.1f}명, "
          f"포로 평균 {statistics.mean(r['prisoners'] for r in runs):.0f}명, "
          f"후계 교체 평균 {statistics.mean(r['successions'] for r in runs):.1f}회")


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

    skill_file = load("skills.json")
    data = {
        "officers": load("officers.json")["officers"],
        "cities": load("cities.json")["cities"],
        "skills": {s["id"]: s for s in skill_file["skills"]},
        "skill_assignments": {a["officer_id"]: a["skill_id"]
                              for a in skill_file["assignments"]},
        "skill_generic": skill_file.get("generic_rule") or {},
        "events": load("events.json")["events"],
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
