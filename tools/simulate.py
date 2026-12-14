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
  python3 tools/simulate.py --economy                    # 새 경제 설계 검증
  python3 tools/simulate.py --economy --set auto_cost_scale=0.5
  python3 tools/simulate.py --economy --units            # 병종 비율/유지비 검증
  python3 tools/simulate.py --economy --units --set unit_cost_scale=1
"""
import argparse
import collections
import json
import math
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
    # --- 새 경제 설계 (기본 꺼짐, --economy 로 켬) ---
    "economy_enabled": 0,        # 1이면 유지보수 자동화/기력/병/재해/훈련 시스템 적용
    "auto_cost_scale": 1.0,      # 자동화 구독 비용 배율 (저렴 0.5 / 표준 1.0 / 비쌈 1.5)
    "auto_scout_cost": 2,        # 인접(국경) 도시 정탐 월 비용
    "auto_security_base": 2,    # 치안 유지 기본 비용 (+개발도 비례)
    "auto_security_dev": 0.03,
    "auto_water_base": 2,       # 치수 유지 기본 비용 (+중요도 비례)
    "auto_water_importance": 0.7,
    "auto_training_per_1000": 0.3, # 훈련 유지: 병력 1000당 월 비용
    "bandit_threshold": 30,      # 치안 이 값 미만이면 도적 침입 확률 발생
    "disaster_chance": 0.8,      # 도시당 월 재해 발생 확률(%)
    "command_stamina_cost": 25,  # 수동 명령 1회 장수 기력 소모
    # 자동개간/자동상업 구독 (본체 EconomyUnits와 동일): 자동 상한은
    # 담당 장수 관련 능력치에 비례 (개간/상업 30+0.7×능력치,
    # 치안 20+0.75×점수, 훈련 30+0.6×통솔). auto_cap_by_officer=0이면
    # 옛 고정 상한(치안 50/훈련 70/개간·상업 65)으로 비교 실험 가능.
    "auto_cultivation_base": 0.5,       # 도시당 월 기본 비용
    "auto_cultivation_importance": 0.1,
    "auto_commerce_base": 0.6,
    "auto_commerce_importance": 0.12,
    "auto_cap_by_officer": 1,
    "cultivation_manual_cap": 95,
    "stamina_regen": 10,         # 월 기력 회복
    # --- 병종 비율/유지비 설계 (기본 꺼짐, --units 로 켬) ---
    "units_enabled": 0,          # 1이면 병종 구성/유지비/성문·장수체력 전투 적용
    "unit_cost_scale": 0.5,      # 병종 유지비 프리미엄 배율 (저렴 0.25 / 표준 0.5 / 비쌈 1.0)
    "unit_cavalry_discount": 0.7,  # 서량/북방 세력 기병 유지비 할인 배율
    "gate_scale": 1.0,           # 성문 내구도 배율 (파괴 성공률 80% 안팎 목표, UNIT_SIM 권장)
    "wall_fire_scale": 1.7,      # 성벽 사격(화살/연노/돌) 피해 배율
    "ladder_threshold": 115.0,   # 사다리 설치에 필요한 누적 진척도
    "ladder_strength": 0.9,      # 사다리 설치 후 성벽 위 공격 강도 배율
    "wall_shelter_general_factor": 0.08,  # 성벽 아래 사각지대 장수 피해 배율 (성문 파괴 전·사다리 전)
    "guard_cavalry_max_ratio": 0.10,      # 사각지대에서 보호되는 근위 기마병 최대 비율
    "wall_hp_scale": 0.8,                # 성벽 내구도 = 성문 내구도 × 이 값 (투석거만 허뭄)
    "catapult_wall_dps": 80.0,            # 투석거 비율 100% 기준 성벽 DPS
    "catapult_crew_exposure": 1.3,        # 투석거 운용 병력 성벽 사격 노출 배율
    "ram_fire_intel_threshold": 55,       # 화염화살이 의미 있어지는 수비 장수 지력
    "ram_fire_chance_per_intel": 0.0045,  # 지력 1당 시도 1회 충차 발화 확률
    "ram_fire_auto_interval": 3,          # 오토 화염화살 시도 간격(라운드)
    "ram_fire_auto_min_chance": 0.045,     # 오토가 쏘는 최소 발화 확률
    "ram_fire_stamina_per_intel": 0.06,   # 시도 1회 기력 = 지력 × 이 값(올림)
    # --- 수전 / 전투용 배 (본체 EconomyUnits와 동일) ---
    "warship_premium_per_1000": 1.5,  # 전투용 배 100% 기준 병력 1000당 월 프리미엄
    "naval_discount_factor": 0.6,     # 강동/수군 세력 배 유지비 할인
    "naval_bridge_threshold": 120.0,   # 다리 연결 누적 진척도
    "naval_archer_high_ground": 0.6,  # 전투용 배 100%에서 궁병 DPS +60%
    "naval_cavalry_factor": 0.2,      # 수전에서 기마병 전투력 배율
    "naval_heavy_cav_factor": 0.15,
    "naval_siege_factor": 0.1,        # 투석거/충차는 배 위에서 거의 무용
    # --- 군사/모사·외교 상황 관리 (본체 DiplomacyAdvisor와 동일) ---
    "diplomacy_enabled": 1,      # 0이면 옛 외교(관계 40+ 동맹만)로 비교
    "leadership_formation_enabled": 1,  # 0이면 통솔 진형 속도 반영 전으로 비교
    "war_duration_months": 6,
    "nonaggression_months": 12,
}
NAVAL_CROSSINGS = {"yangtze", "yellow_river", "huai_river", "sea"}
NAVAL_DISCOUNT_FACTIONS = {"SunJian", "SunCe", "SunQuan", "Wu", "ShiXie"}

# 병종: 월 유지비(병력 1000당, 기본 유지비 25와의 차액이 프리미엄/환급),
# 장수 체력 DPS, 병력 DPS, 성문 DPS (전부 병력 1000당 라운드당)
UNIT_TYPES = {
    #          유지비  장수DPS 병력DPS 성문DPS
    "infantry": (23,     7,      10,     7),    # 기본 보병 (창병 성격)
    "archer":   (26,     13,     9,      3),    # 궁병
    "repeater": (30,     19,     12,     5),    # 연노병
    "cavalry":  (32,     15,     13,     2),    # 기마병
    "heavy_cav": (45,    21,     16,     3),    # 중장기마병 (유지비 최고)
    "catapult": (28,     6,      8,      55),   # 투석거 (공성 전용)
    "ram":      (26,     4,      6,      85),   # 충차 (공성 전용)
}
UNIT_ORDER = list(UNIT_TYPES)

# 병종 비율 프리셋 (투자 비율 = 그대로 병종 구성 비율)
UNIT_PRESETS = {
    "balanced": {"infantry": .45, "archer": .15, "repeater": .05,
                 "cavalry": .15, "heavy_cav": .05, "catapult": .08, "ram": .07},
    "infantry": {"infantry": .75, "archer": .10, "repeater": 0,
                 "cavalry": .05, "heavy_cav": 0, "catapult": .05, "ram": .05},
    "archer":   {"infantry": .35, "archer": .35, "repeater": .15,
                 "cavalry": .05, "heavy_cav": 0, "catapult": .05, "ram": .05},
    "cavalry":  {"infantry": .30, "archer": .10, "repeater": 0,
                 "cavalry": .35, "heavy_cav": .15, "catapult": .05, "ram": .05},
    "siege":    {"infantry": .35, "archer": .15, "repeater": 0,
                 "cavalry": .05, "heavy_cav": 0, "catapult": .25, "ram": .20},
}
PRESET_ORDER = list(UNIT_PRESETS)
PRESET_KO = {"balanced": "균형형", "infantry": "보병형", "archer": "궁병형",
             "cavalry": "기병형", "siege": "공성형"}

# 상성: 공격 병종 -> 방어 병종 배율 (없는 조합은 1.0)
UNIT_MATCHUP = {
    "infantry": {"cavalry": 1.25, "heavy_cav": 1.15, "archer": 0.9},
    "archer":   {"infantry": 1.15, "cavalry": 0.7, "heavy_cav": 0.75,
                 "catapult": 1.2, "ram": 1.2},
    "repeater": {"infantry": 1.25, "cavalry": 0.65, "heavy_cav": 0.7,
                 "catapult": 1.2, "ram": 1.2},
    "cavalry":  {"archer": 1.4, "repeater": 1.4, "infantry": 0.8,
                 "catapult": 1.3, "ram": 1.3},
    "heavy_cav": {"archer": 1.3, "repeater": 1.3, "infantry": 0.95,
                  "cavalry": 1.1, "catapult": 1.3, "ram": 1.3},
    "catapult": {"infantry": 0.6, "archer": 0.6, "repeater": 0.6,
                 "cavalry": 0.6, "heavy_cav": 0.6},
    "ram":      {"infantry": 0.6, "archer": 0.6, "repeater": 0.6,
                 "cavalry": 0.6, "heavy_cav": 0.6},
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



def initial_commerce(city):
    """도시 초기 상업수치. 본체 EconomyUnits.InitialCommerce와 동일."""
    v = 32 + city["importance"] * 6
    bonus = {"coast": 9, "river": 7, "lake": 5, "plain": 4, "basin": 3,
             "oasis": 3, "steppe": -2, "plateau": -3, "frontier": -4,
             "mountain": -6, "desert": -5}
    v += sum(bonus.get(t, 0) for t in city.get("terrain") or [])
    return max(20, min(78, v))


def initial_cultivation(city):
    """도시 초기 개간수치(비옥도). 본체 EconomyUnits.InitialCultivation와 동일."""
    v = 34 + city["importance"] * 6
    bonus = {"plain": 8, "river": 6, "lake": 5, "basin": 4, "coast": 3,
             "oasis": 2, "steppe": -2, "plateau": -3, "frontier": -4,
             "mountain": -8, "desert": -10}
    v += sum(bonus.get(t, 0) for t in city.get("terrain") or [])
    return max(20, min(78, v))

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
            # 빈도시: 호족·지방세력 민병대 (방어 전용, GameState.MilitiaCap)
            cs["troops"] = (350 + c["importance"] * 300 + dev * 5) \
                if own == "Neutral" else self.troop_cap(cs) * 6 // 10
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
        self.marriage_alliances = set()
        self.broken_alliances = {}
        self.title_rank = {fid: 0 for fid in self.factions}
        self.has_seal = {"YuanShu"} & set(self.factions)
        self.abdication = set()
        self.diplomatic_trust = {fid: 0 for fid in self.factions}
        self.title_stats = collections.Counter()
        self.war_until = {}
        self.nonaggression_until = {}
        self.goodwill = {}
        self.last_diplomacy = {}
        self.diplo = collections.Counter()
        self._advisor_cache = {}
        self.attacks = 0
        self.captures = 0
        self.last_capture_turn = 0
        self.extinct_turn = {}
        self.victory = None  # (faction_id, turn)
        self.fired_events = set()
        self.events_fired = 0
        # 새 경제 설계 상태
        self.economy = bool(params.get("economy_enabled"))
        self.stamina = {}
        self.illness = {}          # 0 건강 / 1 가벼운 병 / 2 심한 병
        self.stat_penalty = {}     # 영구 능력치 하락 누적 (원본 데이터는 건드리지 않음)
        self.officer_last_command = {}
        self.eco = collections.Counter()
        self.gold_peak = {fid: 1000 for fid in self.factions}
        self.gold_history = []     # (turn, {fid: gold}) 12턴 간격
        for cs in self.cities.values():
            cs["security"] = 50
            cs["training"] = 50.0
            cs["water_damage"] = 0
            cs["cultivation"] = initial_cultivation(cs["def"])
            cs["commerce"] = initial_commerce(cs["def"])
            cs["auto"] = False     # 이번 달 자동화 구독 활성 여부
            cs["scout"] = False
        # 병종 설계 상태
        self.units = bool(params.get("units_enabled"))
        self.unit = collections.Counter()
        self.captures_by_faction = collections.Counter()
        self.preset_of = {}
        self.comp_of = {}          # 실제 적용 중인 병종 구성 (유지비 부족 시 다운그레이드)
        self.cavalry_discount = {}
        self.warship_target = {}
        self.warship_effective = {}
        self.naval_discount = {}
        if self.units:
            # 프리셋 성과를 세력 강약과 분리해 보기 위해 시드마다 배정을 회전
            fids = [f["id"] for f in scenario["factions"] if f["id"] != "Neutral"]
            for i, fid in enumerate(fids):
                preset = PRESET_ORDER[(i + seed) % len(PRESET_ORDER)]
                self.preset_of[fid] = preset
                self.comp_of[fid] = dict(UNIT_PRESETS[preset])
                cap = self.cities.get(
                    self.factions[fid]["def"].get("capital_city_id") or "")
                # 서량(경도 108 이하) / 북방(위도 36 이상) 세력은 기병 유지비 할인
                self.cavalry_discount[fid] = bool(
                    cap and (cap["def"]["longitude"] <= 108
                             or cap["def"]["latitude"] >= 36))
            self.preset_of["Neutral"] = "infantry"
            self.comp_of["Neutral"] = dict(UNIT_PRESETS["infantry"])
            self.cavalry_discount["Neutral"] = False
            # 전투용 배 비율: 수군 세력 60%, 강/해안 수도 40%, 그 외 20%
            self.warship_target = {}
            self.warship_effective = {}
            self.naval_discount = {}
            for fid in fids + ["Neutral"]:
                cap = self.cities.get(
                    self.factions[fid]["def"].get("capital_city_id") or "") \
                    if fid in self.factions else None
                self.naval_discount[fid] = fid in NAVAL_DISCOUNT_FACTIONS
                terrain = cap["def"].get("terrain") or [] if cap else []
                ratio = 0.2 if fid == "Neutral" else \
                    0.6 if self.naval_discount[fid] else \
                    0.4 if any(t in terrain for t in
                               ("river", "coast", "lake")) else 0.2
                self.warship_target[fid] = ratio
                self.warship_effective[fid] = ratio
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
        income = income * (100 + best) // 100
        if self.economy:
            # 개간수치(쌀수입): 50에서 1.0배, 65에서 1.03배,
            # 수동 상한 95에서 1.09배, 방치해 20이면 0.94배
            cult = max(0, min(100, cs.get("cultivation", 55)))
            income = income * (900 + cult * 2) // 1000
            # 상업수치: 50에서 1.0배, 65에서 약 1.045배, 95에서 1.135배
            comm = max(0, min(100, cs.get("commerce", 50)))
            income = income * (850 + comm * 3) // 1000
        if self.economy and cs.get("water_damage"):
            loss = income * cs["water_damage"] // 200  # 피해 100이면 수입 절반
            self.eco["disaster_income_loss"] += loss
            income -= loss
        return income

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

    def auto_score(self, cs, kind, officers_by_city=None):
        """자동 항목 담당 점수: 도시 내 관련 능력치 최고 장수.
        본체 EconomyUnits.AutoRelevantScore와 동일 (지정 담당관은
        플레이어 전용이라 시뮬레이터에서는 자동 선정만)."""
        if officers_by_city is None:
            officers_by_city = {}
            for oid, cid in self.officer_city.items():
                officers_by_city.setdefault(cid, []).append(oid)
        best = 35.0  # 담당 장수 없을 때 관청 수준
        for oid in officers_by_city.get(cs["def"]["id"], []):
            if self.officer_faction.get(oid) != cs["owner"]:
                continue
            st = self.officers[oid]["stats"]
            pen = self.stat_penalty.get(oid, 0)
            def eff(k):
                return max(1, st[k] - pen)
            if kind == "security":
                score = eff("charm") * 0.45 + eff("might") * 0.35 \
                    + eff("leadership") * 0.20
            elif kind == "water":
                score = eff("might") * 0.7 + eff("politics") * 0.3
            elif kind == "training":
                score = eff("leadership")
            elif kind == "cultivation":
                score = eff("politics")
            elif kind == "search":
                score = eff("intelligence") * 0.7 + eff("charm") * 0.3
            else:  # commerce/scout/spy: 지력
                score = eff("intelligence")
            best = max(best, min(110.0, score))
        if self.p.get("diplomacy_enabled"):
            # 군사/모사 보정 (본체 AdvisorAutoBonus와 동일, 최대 +4)
            adv = self.advisor_score(cs["owner"])
            if adv > 60:
                best = min(110.0, best + min(4.0, (adv - 60) * 0.08))
        return best

    def auto_cap(self, cs, kind, officers_by_city=None):
        """담당 능력치 비례 자동 상한 (본체 AutoCapForScore와 동일).
        auto_cap_by_officer=0이면 옛 고정 상한."""
        if not self.p.get("auto_cap_by_officer"):
            return {"security": 50, "training": 70.0,
                    "cultivation": 65, "commerce": 65}[kind]
        score = self.auto_score(cs, kind, officers_by_city)
        if kind == "security":
            return min(95.0, 20 + score * 0.75)
        if kind == "training":
            return min(90.0, 30 + score * 0.6)
        return min(100.0, 30 + score * 0.7)  # cultivation/commerce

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

    # ---------- 군사/모사·외교 상황 (DiplomacyAdvisor 재현) ----------
    def advisor_score(self, fid):
        if fid in self._advisor_cache:
            return self._advisor_cache[fid]
        ruler = self.factions.get(fid, {}).get("ruler")
        ints = []
        for oid, f in self.officer_faction.items():
            if f != fid or oid == ruler or oid in self.dead:
                continue
            if oid in self.prisoner_of:
                continue
            ints.append(max(1, self.officers[oid]["stats"]["intelligence"]
                            - self.stat_penalty.get(oid, 0)))
        ints.sort(reverse=True)
        if not ints:
            score = 0.0
        else:
            bonus = min(8.0, sum(max(0, i - 60) * 0.15
                                 for i in ints[1:4]))
            score = min(110.0, ints[0] + bonus)
        self._advisor_cache[fid] = score
        return score

    def at_war(self, a, b):
        if a == b or "Neutral" in (a, b):
            return False
        return self.war_until.get(self.pair_key(a, b), -1) >= self.turn

    def has_nonaggression(self, a, b):
        if a == b or "Neutral" in (a, b):
            return False
        return self.nonaggression_until.get(
            self.pair_key(a, b), -1) >= self.turn

    def war_enemies(self, fid):
        return [o for o in self.factions
                if o not in (fid, "Neutral")
                and self.factions[o]["alive"] and self.at_war(fid, o)]

    def neighbor_factions(self, fid):
        result = set()
        for cs in self.cities_of(fid):
            for conn in cs["def"].get("connections") or []:
                owner = self.cities[conn["to"]]["owner"]
                if owner not in (fid, "Neutral"):
                    result.add(owner)
        return result

    def best_envoy_score(self, fid):
        best = 40.0
        for oid, f in self.officer_faction.items():
            if f != fid:
                continue
            st = self.officers[oid]["stats"]
            pen = self.stat_penalty.get(oid, 0)
            best = max(best, (st["intelligence"] - pen) * 0.6
                       + (st["charm"] - pen) * 0.4)
        return best

    def diplomacy_evaluate(self, a, b, kind):
        """(eligible, chance, required_relation) — 본체 Evaluate 재현."""
        if not self.factions[b]["alive"] or b == "Neutral":
            return False, 0, 0
        rel = self.relation(a, b)
        at_war = self.at_war(a, b)
        allied = self.allied(a, b)
        nonagg = self.has_nonaggression(a, b)
        goodwill = max(0, self.goodwill.get(self.pair_key(a, b), 0))
        my_wars = set(self.war_enemies(a))
        their_wars = set(self.war_enemies(b))
        common = len((my_wars & their_wars) - {a, b})
        their_other = len(their_wars - {a})
        my_other = len(my_wars - {b})
        trust = 10 if (nonagg and kind == "alliance") else 0
        conflict = 0
        for other in self.factions:
            if other in (a, b, "Neutral") or not self.factions[other]["alive"]:
                continue
            if self.allied(b, other) and self.at_war(a, other):
                conflict -= 12
            if self.allied(a, other) and self.at_war(b, other):
                conflict -= 12
        conflict = max(-24, conflict)
        envoy = max(-8, min(10, round((self.best_envoy_score(a) - 60) * 0.25)))
        adv = self.advisor_score(a)
        advisor = max(-3, min(7, round((adv - 60) * 0.15))) if adv else 0
        goodwill_f = min(12, goodwill // 2)
        power = max(-10, min(10, round(
            (len(self.cities_of(a)) - len(self.cities_of(b))) * 1.5)))
        border = (8 if kind == "nonaggression" else 5) \
            if b in self.neighbor_factions(a) else 0
        if kind == "alliance":
            base, rel_f = 15, max(-35, min(35, round(rel * 0.35)))
            common_f = min(16, common * 8)
            their_f = min(14, their_other * 7)
            our_f = -min(9, my_other * 3)
            required = max(10, 40 - common * 8 - their_other * 5
                           - min(10, goodwill // 2) - (10 if nonagg else 0))
            eligible = not allied and not at_war and rel >= required
        elif kind == "nonaggression":
            base, rel_f = 35, max(-25, min(25, round(rel * 0.25)))
            common_f = min(8, common * 4)
            their_f = min(10, their_other * 5)
            our_f = -min(6, my_other * 2)
            required = max(-30, -10 - common * 5 - their_other * 4
                           - min(8, goodwill // 2))
            eligible = not allied and not nonagg and not at_war \
                and rel >= required
        else:  # peace
            base, rel_f = 30, max(-15, min(15, round(rel * 0.15)))
            common_f = min(8, common * 4)
            their_f = min(16, their_other * 8)
            our_f = -min(10, my_other * 5)
            required = -100
            eligible = at_war
        last = self.last_diplomacy.get((self.pair_key(a, b), kind), -99)
        if self.turn - last < 3:
            eligible = False
        chance = max(5, min(95, base + rel_f + envoy + advisor + common_f
                            + their_f + our_f + goodwill_f + power + border
                            + trust + conflict))
        return eligible, chance, required

    def send_gift(self, a, b):
        if self.factions[a]["gold"] < 500:
            return False
        self.factions[a]["gold"] -= 500
        self.add_relation(a, b, 15)
        k = self.pair_key(a, b)
        self.goodwill[k] = min(24, self.goodwill.get(k, 0) + 6)
        self.diplo["gifts"] += 1
        return True

    def propose_diplomacy(self, a, b, kind):
        eligible, chance, _ = self.diplomacy_evaluate(a, b, kind)
        if not eligible:
            return False
        self.last_diplomacy[(self.pair_key(a, b), kind)] = self.turn
        self.diplo[kind + "_proposals"] += 1
        if self.rng.randrange(100) < chance:
            k = self.pair_key(a, b)
            if kind == "alliance":
                self.alliances.add(k)
                self.war_until.pop(k, None)
                self.add_relation(a, b, 10)
            elif kind == "nonaggression":
                self.nonaggression_until[k] = \
                    self.turn + int(self.p["nonaggression_months"])
                self.add_relation(a, b, 5)
            else:
                self.war_until.pop(k, None)
                self.nonaggression_until[k] = self.turn + 6
                self.add_relation(a, b, 10)
            self.diplo[kind + "_success"] += 1
            return True
        self.add_relation(a, b, -2 if kind == "peace" else -5)
        return False

    def diplomacy_recommendations(self, fid):
        """(score, target, kind_or_gift, chance) 목록, 본체 제안 재현."""
        recs = []
        my_wars = len(self.war_enemies(fid))
        neighbors = self.neighbor_factions(fid)
        for other in self.factions:
            if other in (fid, "Neutral") or not self.factions[other]["alive"]:
                continue
            at_war = self.at_war(fid, other)
            rel = self.relation(fid, other)
            if at_war and my_wars >= 2:
                ok, chance, _ = self.diplomacy_evaluate(fid, other, "peace")
                if ok:
                    recs.append((100 + chance, other, "peace", chance))
                continue
            if at_war or self.allied(fid, other):
                continue
            ok, chance, _ = self.diplomacy_evaluate(fid, other, "alliance")
            my_w = set(self.war_enemies(fid))
            their_w = set(self.war_enemies(other))
            if ok and (my_w & their_w) - {fid, other}:
                recs.append((70 + chance, other, "alliance", chance))
                continue
            if other in neighbors and my_wars >= 1 \
                    and not self.has_nonaggression(fid, other):
                ok, chance, _ = self.diplomacy_evaluate(
                    fid, other, "nonaggression")
                if ok:
                    recs.append((60 + chance // 2, other,
                                 "nonaggression", chance))
                    continue
            if other in neighbors and rel < 20:
                recs.append((40 + (20 - rel) // 2, other, "gift", 100))
                continue
            if ok and rel >= 40:
                recs.append((50 + chance // 2, other, "alliance", chance))
        recs.sort(reverse=True)
        adv = self.advisor_score(fid)
        return recs[:3 if adv >= 85 else 2 if adv >= 65 else 1]

    # ---------- 전투 (BattleResolver 재현) ----------
    def officer_factor(self, o):
        return 0.6 if o is None else 0.6 + battle_power(o) / 250.0

    # 통솔 진형 (본체 BattleResolver와 동일): 통솔 50이 기존 기준.
    def leadership_of(self, o):
        if not self.p.get("leadership_formation_enabled"):
            return 50
        return 50 if o is None else max(0, min(100, o["stats"]["leadership"]))

    def formation_speed(self, o):
        return 0.5 + self.leadership_of(o) / 100.0

    def formation_transition(self, o):
        return 0.85 + self.leadership_of(o) / 333.0

    def unformed_vulnerability(self, o):
        return max(1.45, min(1.75, 1.75 - self.leadership_of(o) * 0.003))

    def initial_readiness(self, o, defender=False):
        r = 0.72 + self.leadership_of(o) * 0.0028
        if defender:
            r += 0.09
        return min(1.0, r)

    def advance_readiness(self, readiness, o):
        rate = min(0.45, 0.28 * self.formation_speed(o))
        return min(1.0, readiness + (1.0 - readiness) * rate)

    def formation_taken(self, readiness):
        return 1.0 + (0.86 - readiness) * 0.35

    def disrupt_formation(self, readiness, o):
        return min(readiness, 0.45 + self.leadership_of(o) * 0.003)

    # ----- 병종 헬퍼 -----
    def comp_dps(self, comp, idx, siege_engaged=False):
        """병종 구성의 가중 DPS (idx: 1=장수, 2=병력, 3=성문).
        siege_engaged면 공성 성문 단계에서 후방 대기하는
        기마병/중장기마병 기여를 제외한다."""
        return sum(comp.get(u, 0) * UNIT_TYPES[u][idx] for u in UNIT_ORDER
                   if not (siege_engaged
                           and u in ("cavalry", "heavy_cav")))

    def comp_matchup(self, atk_comp, def_comp):
        total = 0.0
        for a in UNIT_ORDER:
            if not atk_comp.get(a):
                continue
            for d in UNIT_ORDER:
                if def_comp.get(d):
                    total += atk_comp[a] * def_comp[d] * \
                        UNIT_MATCHUP.get(a, {}).get(d, 1.0)
        return total

    def comp_dps_naval(self, comp, idx, warship, ranged_only):
        """수전 DPS: 기마병/공성 병기 약화, 궁병 고지 사격 보너스."""
        high = 1.0 + max(0.0, min(1.0, warship)) * \
            self.p["naval_archer_high_ground"]
        factor = {"infantry": 1.05, "archer": high, "repeater": high,
                  "cavalry": self.p["naval_cavalry_factor"],
                  "heavy_cav": self.p["naval_heavy_cav_factor"],
                  "catapult": self.p["naval_siege_factor"] * 3,
                  "ram": self.p["naval_siege_factor"]}
        return sum(comp.get(u, 0) * UNIT_TYPES[u][idx] * factor[u]
                   for u in UNIT_ORDER
                   if not ranged_only or u in ("archer", "repeater",
                                               "catapult"))

    def estimated_warship_due(self, fid):
        if not self.units or fid not in self.warship_target:
            return 0.0
        total = sum(cs["troops"] for cs in self.cities_of(fid))
        due = total / 1000.0 * self.warship_target[fid] * \
            self.p["warship_premium_per_1000"]
        if self.naval_discount.get(fid):
            due *= self.p["naval_discount_factor"]
        return due


    # ----- 명중/접촉 기반 피해 (본체 BattleResolver와 동일) -----
    def _binomial(self, n, p):
        if n <= 0 or p <= 0:
            return 0
        count = int(n)
        if self.rng.random() < n - count:
            count += 1
        if count <= 0:
            return 0
        if count < 30:
            return sum(1 for _ in range(count) if self.rng.random() < p)
        mean = count * p
        sd = math.sqrt(count * p * (1 - p))
        return max(0, min(count, round(self.rng.gauss(mean, sd))))

    def troop_hit_damage(self, expected, arrow):
        if expected <= 0:
            return 0.0
        p_hit = 0.5 if arrow else 0.75
        p_lethal = 0.92 if arrow else 0.8
        graze_incap = 0.1 if arrow else 0.2
        attempts = expected / (p_hit * (p_lethal + (1 - p_lethal) * graze_incap))
        hits = self._binomial(attempts, p_hit)
        deaths = self._binomial(hits, p_lethal)
        grazes = hits - deaths
        if arrow:
            self.unit["arrow_hits"] += hits
            self.unit["arrow_deaths"] += deaths
            self.unit["arrow_grazes"] += grazes
        else:
            self.unit["melee_deaths"] += deaths
        return deaths + grazes * graze_incap

    def general_hit_damage(self, expected, arrow):
        if expected <= 0:
            return 0.0
        p_hit = 0.35 if arrow else 0.7
        hits = self._binomial(expected / (p_hit * 25.0), p_hit)
        if arrow:
            self.unit["general_arrow_hits"] += hits
        return hits * 25.0

    def _arrow_share(self, comp):
        total = sum(comp.values()) or 1.0
        return (comp.get("archer", 0) + comp.get("repeater", 0)) / total

    def mixed_troop_damage(self, expected, comp):
        share = self._arrow_share(comp)
        return self.troop_hit_damage(expected * share, True) + \
            self.troop_hit_damage(expected * (1 - share), False)

    def mixed_general_damage(self, expected, comp):
        share = self._arrow_share(comp)
        return self.general_hit_damage(expected * share, True) + \
            self.general_hit_damage(expected * (1 - share), False)

    def comp_upkeep(self, fid, comp):
        """병력 1000당 월 유지비 (기병 할인 세력 반영)."""
        total = 0.0
        for u in UNIT_ORDER:
            cost = UNIT_TYPES[u][0]
            if u in ("cavalry", "heavy_cav") and self.cavalry_discount.get(fid):
                cost *= self.p["unit_cavalry_discount"]
            total += comp.get(u, 0) * cost
        return total

    def unit_power_factor(self, fid, attacker):
        """AI 공격 판단용 병종 전력 보정 (균형형=약 1.0)."""
        if not self.units or fid not in self.comp_of:
            return 1.0
        comp = self.comp_of[fid]
        factor = (self.comp_dps(comp, 1) / 10.5) ** 0.5
        if attacker:  # 공성전: 성문 파괴 속도도 전력에 반영
            factor *= (self.comp_dps(comp, 3) / 14.0) ** 0.25
        return factor

    def effective_power(self, officer, troops, defender, training=50.0, fid=None):
        eff = skill_effects(self.data, officer)
        pct = eff.get("defense_pct", 0) if defender else eff.get("attack_pct", 0)
        p = troops * self.officer_factor(officer) * (1 + pct / 100.0)
        if self.economy:
            p *= 0.8 + training / 250.0  # 훈련 50=1.0, 20=0.88, 70(자동 상한)=1.08
            if officer is not None:
                p *= 1.0 - self.stat_penalty.get(officer["id"], 0) / 200.0
                if self.illness.get(officer["id"], 0) >= 2:
                    p *= 0.85
        if self.units and fid:
            p *= self.unit_power_factor(fid, not defender)
        return p * self.p["defender_bonus"] if defender else p

    def resolve_battle(self, atk_officer, atk_troops, def_officer, def_troops,
                       atk_training=50.0, def_training=50.0,
                       atk_fid=None, def_fid=None, def_city=None,
                       crossing=None):
        if self.units and crossing in NAVAL_CROSSINGS:
            return self._resolve_battle_naval(
                atk_officer, atk_troops, def_officer, def_troops,
                atk_training, def_training, atk_fid, def_fid)
        if self.units:
            return self._resolve_battle_units(
                atk_officer, atk_troops, def_officer, def_troops,
                atk_training, def_training, atk_fid, def_fid, def_city)
        atk = self.effective_power(atk_officer, atk_troops, False, atk_training) \
            * (0.85 + self.rng.random() * 0.3)
        dfn = self.effective_power(def_officer, def_troops, True, def_training) \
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

    def _general_hp(self, officer):
        if officer is None:
            return 700.0
        s = officer["stats"]
        hp = 600 + s["leadership"] * 4 + s["might"] * 3
        hp -= self.stat_penalty.get(officer["id"], 0) * 5
        if self.economy and self.illness.get(officer["id"], 0) >= 2:
            hp *= 0.8
        return hp

    def _resolve_battle_units(self, atk_officer, atk_troops, def_officer,
                              def_troops, atk_training, def_training,
                              atk_fid, def_fid, def_city):
        """와룡전 모티브: 공성전은 성문을 깨야 수비 장수를 공격 가능.
        적 장수 체력 0이면 패배·퇴각. 야전(성문 없음)은 바로 장수전."""
        atk_comp = self.comp_of.get(atk_fid) or UNIT_PRESETS["infantry"]
        def_comp = self.comp_of.get(def_fid) or UNIT_PRESETS["infantry"]
        atk_hp = self._general_hp(atk_officer)
        def_hp = self._general_hp(def_officer)
        atk_hp0, def_hp0 = atk_hp, def_hp
        atk_readiness = self.initial_readiness(atk_officer)
        def_readiness = self.initial_readiness(def_officer, True)
        atk_formation_round = 0
        def_formation_round = 0
        gate = 0.0
        if def_city is not None:
            gate = (450 + def_city["def"]["importance"] * 220
                    + def_city["development"] * 6) * self.p["gate_scale"]
            if def_fid == "Neutral":
                gate *= 0.45  # 민병대 성문 방어 약함
        gate0 = gate
        a_troops, d_troops = float(atk_troops), float(def_troops)
        a0, d0 = max(1.0, a_troops), max(1.0, d_troops)
        atk_fac = self.officer_factor(atk_officer) * (0.8 + atk_training / 250.0)
        def_fac = self.officer_factor(def_officer) * (0.8 + def_training / 250.0)
        atk_eff = skill_effects(self.data, atk_officer)
        def_eff = skill_effects(self.data, def_officer)
        atk_fac *= 1 + atk_eff.get("attack_pct", 0) / 100.0
        def_fac *= 1 + def_eff.get("defense_pct", 0) / 100.0
        match_a = self.comp_matchup(atk_comp, def_comp)
        match_d = self.comp_matchup(def_comp, atk_comp)
        # 원거리 병종만 성문 너머로 쏠 수 있음
        ranged = ("archer", "repeater", "catapult")
        def_ranged_dps = sum(def_comp.get(u, 0) * UNIT_TYPES[u][1] for u in ranged)
        atk_ranged_troop_dps = sum(atk_comp.get(u, 0) * UNIT_TYPES[u][2]
                                   for u in ranged)
        gate_rounds = 0
        rounds = 0
        won = None
        # 성벽 사격: 궁병/연노병 비율 + 돌 던지기(병종 무관 기본 방어).
        # 도시 중요도/개발도가 높을수록 성벽 방어가 강하다.
        wall_factor = 1.0
        if def_city is not None:
            wall_factor = (0.75 + def_city["def"]["importance"] * 0.08
                           + def_city["development"] / 400.0)
        wall_troop_dps = (sum(def_comp.get(u, 0) * UNIT_TYPES[u][2]
                              for u in ("archer", "repeater")) + 3.0) \
            * wall_factor * self.p["wall_fire_scale"]
        wall_general_dps = (def_ranged_dps * 0.7 + 1.2) \
            * wall_factor * self.p["wall_fire_scale"]
        # 사다리: 성벽에 붙어 있는 라운드가 누적되면 설치된다.
        # 보병 비율이 높을수록 빨리 설치되고, 설치 후에는 성문 파괴 전에도
        # 수비 장수/병력을 직접 공격할 수 있다. 대신 오르는 병력은
        # 성벽 사격에 더 크게 노출된다.
        atk_infantry = atk_comp.get("infantry", 0)
        # 근위 기마병: 기마병+중장기마병 비율 중 최대 10%까지
        # 장수와 함께 성벽 아래 사각지대에서 보호받는다.
        atk_cavalry = (atk_comp.get("cavalry", 0)
                       + atk_comp.get("heavy_cav", 0))
        guard_ratio = min(self.p["guard_cavalry_max_ratio"], atk_cavalry)
        atk_catapult = atk_comp.get("catapult", 0)
        atk_ram = atk_comp.get("ram", 0)
        # 성벽 내구도는 성문과 별도. 투석거만 허물 수 있고,
        # 허물어지면 그 구간으로 돌입한다(성문 파괴와 같은 효과).
        wall = gate0 * self.p["wall_hp_scale"] if gate0 > 0 else 0.0
        breach_round = 0
        ram_burned = False
        ram_burn_round = 0
        catapult_crew_losses = 0.0
        ladder_progress = 0.0
        ladder_round = 0
        wall_losses = 0.0
        for rounds in range(1, 46):
            jitter = 0.9 + self.rng.random() * 0.2
            atk_form_taken = self.formation_taken(atk_readiness)
            def_form_taken = self.formation_taken(def_readiness)
            if not atk_formation_round and atk_readiness >= 0.99:
                atk_formation_round = rounds
            if not def_formation_round and def_readiness >= 0.99:
                def_formation_round = rounds
            if gate > 0 and wall > 0:
                gate_rounds += 1
                if not ladder_round:
                    ladder_progress += (3.5 + atk_infantry * 9.0) \
                        * self.formation_transition(atk_officer)
                    if ladder_progress >= self.p["ladder_threshold"]:
                        ladder_round = rounds
                        atk_readiness = self.disrupt_formation(
                            atk_readiness, atk_officer)
                ladder = bool(ladder_round)
                # 사각지대: 사다리 설치 전에는 장수와 근위 기마병이
                # 성벽 아래 빈공간에 들어가 보호받는다.
                shelter = not ladder
                # 성문 앞 밀집 1.15배, 사다리 오르는 구간 1.6배 노출
                exposure = (self.unformed_vulnerability(atk_officer)
                            if ladder else
                            1.15 * self.unformed_vulnerability(atk_officer)
                            / 1.6)
                # 화염화살(오토): 지력 높은 수비 장수가 충차에 불을
                # 붙임. 시도마다 지력 비례 기력을 쓰고, 기력이
                # 부족하면 못 쏜다. 발화 확률이 기준 이상일 때만
                # 일정 간격으로 시도한다. (수동 타이밍은 본체
                # FireArrowTiming 인터페이스로 연결 예정)
                if atk_ram > 0 and not ram_burned and def_officer:
                    intel = def_officer["stats"]["intelligence"]
                    fire_chance = min(0.25, max(
                        0, intel - self.p["ram_fire_intel_threshold"])
                        * self.p["ram_fire_chance_per_intel"])
                    fire_cost = max(1, math.ceil(
                        intel * self.p["ram_fire_stamina_per_intel"]))
                    if (fire_chance >= self.p["ram_fire_auto_min_chance"]
                            and rounds % self.p["ram_fire_auto_interval"] == 0
                            and self.stamina.get(def_officer["id"], 100)
                            > fire_cost):
                        self._spend_stamina(def_officer["id"], fire_cost)
                        self.unit["ram_fire_attempts"] += 1
                        self.unit["ram_fire_stamina"] += fire_cost
                        if self.rng.random() < fire_chance:
                            ram_burned = True
                            ram_burn_round = rounds
                # 성문은 충차 중심(투석거는 성문을 치지 않음),
                # 근위 외 기마병은 후방 대기라 기여 없음.
                # 충차가 불타면 그 몫만큼 성문 파괴 속도가 떨어짐.
                gate_dps = (self.comp_dps(atk_comp, 3, siege_engaged=True)
                            - atk_catapult * UNIT_TYPES["catapult"][3]
                            - (atk_ram * UNIT_TYPES["ram"][3]
                               if ram_burned else 0.0))
                gate -= a_troops / 1000.0 * max(0.0, gate_dps) \
                    * atk_fac * jitter
                # 투석거는 성벽만 허뭄
                wall -= a_troops / 1000.0 * atk_catapult \
                    * self.p["catapult_wall_dps"] * atk_fac * jitter
                if wall <= 0 and not breach_round:
                    breach_round = rounds
                    atk_readiness = self.disrupt_formation(
                        atk_readiness, atk_officer)
                    def_readiness = self.disrupt_formation(
                        def_readiness, def_officer)
                # 성벽 위 화살/연노/돌이 공격 장수를 깎음
                # (사각지대에서는 거의 닿지 않음)
                atk_hp -= self.general_hit_damage(
                    d_troops / 1000.0 * wall_general_dps
                    * (1.3 if ladder
                       else self.p["wall_shelter_general_factor"])
                    * def_fac * atk_form_taken * jitter, True)
                wall_loss = d_troops / 1000.0 * wall_troop_dps \
                    * exposure * def_fac * atk_form_taken * jitter
                # 기마병 전체가 성벽 사격 희생에서 제외: 근위는
                # 사각지대 보호, 나머지는 후방 대기(피해 없음).
                # 투석거 운용 병력은 사정거리 때문에 성벽 근처까지
                # 들어와 있어 노출이 더 큼.
                wall_loss_base = wall_loss
                wall_loss = wall_loss_base * (
                    (1.0 - atk_cavalry)
                    + atk_catapult
                    * (self.p["catapult_crew_exposure"] - 1.0))
                catapult_crew_losses += (wall_loss_base * atk_catapult
                                         * self.p["catapult_crew_exposure"])
                wall_loss = self.troop_hit_damage(wall_loss, True)
                wall_losses += wall_loss
                a_troops -= self.mixed_troop_damage(
                    (d_troops / 1000.0 * self.comp_dps(def_comp, 2)
                     * match_d * 0.9 * def_fac * jitter)
                    * (1.0 - atk_cavalry) * atk_form_taken,
                    def_comp) + wall_loss
                d_troops -= self.troop_hit_damage(
                    a_troops / 1000.0 * atk_ranged_troop_dps
                    * 0.5 * def_form_taken * atk_fac * jitter, True)
                if ladder:
                    ladder_factor = (0.18 + atk_infantry * 0.35) \
                        * self.p["ladder_strength"]
                    # 사다리를 오르는 것도 기마병은 못 한다(대기 유지)
                    def_hp -= self.general_hit_damage(
                        a_troops / 1000.0
                        * self.comp_dps(atk_comp, 1, siege_engaged=True)
                        * match_a * ladder_factor * atk_fac
                        * def_form_taken * jitter, False)
                    d_troops -= self.troop_hit_damage(
                        a_troops / 1000.0
                        * self.comp_dps(atk_comp, 2, siege_engaged=True)
                        * match_a * ladder_factor * 1.2 * atk_fac
                        * def_form_taken * jitter, False)
            else:
                def_hp -= self.mixed_general_damage(
                    a_troops / 1000.0 * self.comp_dps(atk_comp, 1)
                    * match_a * atk_fac * def_form_taken * jitter, atk_comp)
                atk_hp -= self.mixed_general_damage(
                    d_troops / 1000.0 * self.comp_dps(def_comp, 1)
                    * match_d * def_fac * 1.15 * atk_form_taken * jitter,
                    def_comp)
                a_troops -= self.mixed_troop_damage(
                    d_troops / 1000.0 * self.comp_dps(def_comp, 2)
                    * match_d * 1.7 * def_fac * atk_form_taken * jitter,
                    def_comp)
                d_troops -= self.mixed_troop_damage(
                    a_troops / 1000.0 * self.comp_dps(atk_comp, 2)
                    * match_a * 1.7 * atk_fac * def_form_taken * jitter,
                    atk_comp)
            atk_readiness = self.advance_readiness(atk_readiness, atk_officer)
            def_readiness = self.advance_readiness(def_readiness, def_officer)
            if def_hp <= 0 or d_troops <= d0 * 0.1:
                won = True
                break
            if atk_hp <= 0 or a_troops <= a0 * 0.15:
                won = False
                break
        if won is None:
            won = False  # 45라운드 내 성문/장수를 못 깨면 공격측 퇴각
        self.unit["atk_formation_rounds"] += atk_formation_round or rounds
        self.unit["def_formation_rounds"] += def_formation_round or rounds
        self.unit["atk_formation_speed"] += self.formation_speed(atk_officer)
        self.unit["def_formation_speed"] += self.formation_speed(def_officer)
        self.unit["battles"] += 1
        self.unit["rounds"] += rounds
        if gate0 > 0:
            self.unit["sieges"] += 1
            self.unit["gate_rounds"] += gate_rounds
            if gate <= 0:
                self.unit["gate_broken"] += 1
        if ladder_round:
            self.unit["ladder_installed"] += 1
            self.unit["ladder_rounds"] += ladder_round
        if gate0 > 0 and wall <= 0:
            self.unit["wall_breached"] += 1
            self.unit["breach_rounds"] += breach_round
        if ram_burned:
            self.unit["ram_burned"] += 1
            self.unit["ram_burn_rounds"] += ram_burn_round
        self.unit["catapult_crew_losses"] += catapult_crew_losses
        self.unit["wall_troop_losses"] += wall_losses
        self.unit["atk_loss_ratio"] += max(0.0, 1 - max(0.0, a_troops) / a0)
        self.unit["def_loss_ratio"] += max(0.0, 1 - max(0.0, d_troops) / d0)
        self.unit["atk_hp_loss_ratio"] += max(0.0, 1 - atk_hp / atk_hp0)
        self.unit["def_hp_loss_ratio"] += max(0.0, 1 - def_hp / def_hp0)
        atk_loss_red = atk_eff.get("loss_reduction_pct", 0) / 100.0
        atk_remaining = int(max(0.0, a_troops)
                            + (a0 - max(0.0, a_troops)) * atk_loss_red)
        if won:
            return True, max(1, atk_remaining), 0
        def_remaining = int(max(1.0, d_troops))
        return False, atk_remaining, def_remaining


    def _resolve_battle_naval(self, atk_officer, atk_troops, def_officer,
                              def_troops, atk_training, def_training,
                              atk_fid, def_fid):
        """수전: 배는 고정 지형. 다리가 놓이기 전에는 궁병 고지 사격만,
        연결 후 공선전. 대장선은 맨 후방이라 전방이 무너지기 전에는
        장수 피해 25%. 화염화살로 상대 배를 불태우면 충원 지연으로
        그쪽 병력 DPS -20%. 기마병/공성 병기는 거의 무용."""
        atk_comp = self.comp_of.get(atk_fid) or UNIT_PRESETS["infantry"]
        def_comp = self.comp_of.get(def_fid) or UNIT_PRESETS["infantry"]
        atk_ship = self.warship_effective.get(atk_fid, 0.2)
        def_ship = self.warship_effective.get(def_fid, 0.2)
        atk_hp = self._general_hp(atk_officer)
        def_hp = self._general_hp(def_officer)
        atk_hp0, def_hp0 = atk_hp, def_hp
        atk_readiness = self.initial_readiness(atk_officer)
        def_readiness = self.initial_readiness(def_officer, True)
        atk_formation_round = 0
        def_formation_round = 0
        a_troops, d_troops = float(atk_troops), float(def_troops)
        a0, d0 = max(1.0, a_troops), max(1.0, d_troops)
        atk_fac = self.officer_factor(atk_officer) * (0.8 + atk_training / 250.0)
        def_fac = self.officer_factor(def_officer) * (0.8 + def_training / 250.0) * 1.45
        atk_eff = skill_effects(self.data, atk_officer)
        def_eff = skill_effects(self.data, def_officer)
        atk_fac *= 1 + atk_eff.get("attack_pct", 0) / 100.0
        def_fac *= 1 + def_eff.get("defense_pct", 0) / 100.0
        match_a = 1 + (self.comp_matchup(atk_comp, def_comp) - 1) * 0.5
        match_d = 1 + (self.comp_matchup(def_comp, atk_comp) - 1) * 0.5
        bridge_progress = 0.0
        bridge_round = 0
        atk_burned = def_burned = False
        burn_round = 0
        flagship_round = 0
        archer_losses = 0.0
        won = None
        rounds = 0

        def try_fire(shooter, already):
            nonlocal burn_round
            if already or not shooter:
                return already
            intel = shooter["stats"]["intelligence"]
            chance = min(0.25, max(0, intel
                         - self.p["ram_fire_intel_threshold"])
                         * self.p["ram_fire_chance_per_intel"])
            cost = max(1, math.ceil(
                intel * self.p["ram_fire_stamina_per_intel"]))
            if (chance >= self.p["ram_fire_auto_min_chance"]
                    and rounds % self.p["ram_fire_auto_interval"] == 0
                    and self.stamina.get(shooter["id"], 100) > cost):
                self._spend_stamina(shooter["id"], cost)
                self.unit["naval_fire_attempts"] += 1
                if self.rng.random() < chance:
                    if not burn_round:
                        burn_round = rounds
                    return True
            return already

        for rounds in range(1, 46):
            jitter = 0.9 + self.rng.random() * 0.2
            atk_form_taken = self.formation_taken(atk_readiness)
            def_form_taken = self.formation_taken(def_readiness)
            if not atk_formation_round and atk_readiness >= 0.99:
                atk_formation_round = rounds
            if not def_formation_round and def_readiness >= 0.99:
                def_formation_round = rounds
            if not bridge_round:
                bridge_progress += (6.0 + atk_comp.get("infantry", 0) * 10.0
                                    + atk_ship * 4.0) \
                    * self.formation_transition(atk_officer) \
                    * (0.7 if atk_burned else 1.0)
                if bridge_progress >= self.p["naval_bridge_threshold"]:
                    bridge_round = rounds
                    atk_readiness = self.disrupt_formation(
                        atk_readiness, atk_officer)
                    def_readiness = self.disrupt_formation(
                        def_readiness, def_officer)
            bridged = bool(bridge_round)
            def_burned = try_fire(atk_officer, def_burned)
            atk_burned = try_fire(def_officer, atk_burned)
            atk_burn_f = 0.8 if atk_burned else 1.0
            def_burn_f = 0.8 if def_burned else 1.0
            atk_exposed = a_troops <= a0 * 0.4 or \
                (bridged and rounds - bridge_round >= 20)
            def_exposed = d_troops <= d0 * 0.4 or \
                (bridged and rounds - bridge_round >= 20)
            if (atk_exposed or def_exposed) and not flagship_round:
                flagship_round = rounds
            atk_gf = 1.0 if atk_exposed else 0.25
            def_gf = 1.0 if def_exposed else 0.25
            if not bridged:
                a_loss = d_troops / 1000.0 * self.comp_dps_naval(
                    def_comp, 2, def_ship, True) * match_d * def_fac \
                    * def_burn_f * atk_form_taken * jitter
                d_loss = a_troops / 1000.0 * self.comp_dps_naval(
                    atk_comp, 2, atk_ship, True) * match_a * atk_fac \
                    * atk_burn_f * def_form_taken * jitter
                a_loss = self.troop_hit_damage(a_loss, True)
                d_loss = self.troop_hit_damage(d_loss, True)
                archer_losses += a_loss + d_loss
                a_troops -= a_loss
                d_troops -= d_loss
                atk_hp -= self.general_hit_damage(
                    d_troops / 1000.0 * self.comp_dps_naval(
                        def_comp, 1, def_ship, True) * match_d * def_fac
                    * atk_gf * atk_form_taken * jitter, True)
                def_hp -= self.general_hit_damage(
                    a_troops / 1000.0 * self.comp_dps_naval(
                        atk_comp, 1, atk_ship, True) * match_a * atk_fac
                    * def_gf * def_form_taken * jitter, True)
            else:
                def_hp -= self.mixed_general_damage(
                    a_troops / 1000.0 * self.comp_dps_naval(
                        atk_comp, 1, atk_ship, False) * match_a * atk_fac
                    * def_gf * def_form_taken * jitter, atk_comp)
                atk_hp -= self.mixed_general_damage(
                    d_troops / 1000.0 * self.comp_dps_naval(
                        def_comp, 1, def_ship, False) * match_d * def_fac
                    * atk_gf * 1.1 * atk_form_taken * jitter, def_comp)
                a_troops -= self.mixed_troop_damage(
                    d_troops / 1000.0 * self.comp_dps_naval(
                        def_comp, 2, def_ship, False) * match_d * 1.7
                    * def_fac * def_burn_f * atk_form_taken * jitter, def_comp)
                d_troops -= self.mixed_troop_damage(
                    a_troops / 1000.0 * self.comp_dps_naval(
                        atk_comp, 2, atk_ship, False) * match_a * 1.7
                    * atk_fac * atk_burn_f * def_form_taken * jitter, atk_comp)
            atk_readiness = self.advance_readiness(atk_readiness, atk_officer)
            def_readiness = self.advance_readiness(def_readiness, def_officer)
            if def_hp <= 0 or d_troops <= d0 * 0.1:
                won = True
                break
            if atk_hp <= 0 or a_troops <= a0 * 0.15:
                won = False
                break
        if won is None:
            won = False
        self.unit["atk_formation_rounds"] += atk_formation_round or rounds
        self.unit["def_formation_rounds"] += def_formation_round or rounds
        self.unit["atk_formation_speed"] += self.formation_speed(atk_officer)
        self.unit["def_formation_speed"] += self.formation_speed(def_officer)
        self.unit["battles"] += 1
        self.unit["rounds"] += rounds
        self.unit["naval_battles"] += 1
        if bridge_round:
            self.unit["naval_bridge"] += 1
            self.unit["naval_bridge_rounds"] += bridge_round
        if atk_burned or def_burned:
            self.unit["naval_ship_burned"] += 1
        if flagship_round:
            self.unit["naval_flagship_exposed"] += 1
        self.unit["naval_archer_losses"] += archer_losses
        self.unit["atk_loss_ratio"] += max(0.0, 1 - max(0.0, a_troops) / a0)
        self.unit["def_loss_ratio"] += max(0.0, 1 - max(0.0, d_troops) / d0)
        self.unit["atk_hp_loss_ratio"] += max(0.0, 1 - atk_hp / atk_hp0)
        self.unit["def_hp_loss_ratio"] += max(0.0, 1 - def_hp / def_hp0)
        if won:
            self.unit["naval_atk_wins"] += 1
        atk_loss_red = atk_eff.get("loss_reduction_pct", 0) / 100.0
        atk_remaining = int(max(0.0, a_troops)
                            + (a0 - max(0.0, a_troops)) * atk_loss_red)
        if won:
            return True, max(1, atk_remaining), 0
        return False, atk_remaining, int(max(1.0, d_troops))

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
            k = self.pair_key(fid, defender_faction)
            if self.p.get("diplomacy_enabled") \
                    and self.has_nonaggression(fid, defender_faction):
                self.nonaggression_until.pop(k, None)
                self.goodwill.pop(k, None)
                self.add_relation(fid, defender_faction, -30)
                self.diplo["nonaggression_broken"] += 1
            self.war_until[k] = self.turn + \
                int(self.p["war_duration_months"])
            self.goodwill.pop(k, None)
            self.add_relation(fid, defender_faction, -20)
        defender = self.best_officer_in(to_id, defender_faction)
        self.attacks += 1
        crossing = next((c.get("crossing") for c in
                         frm["def"].get("connections") or []
                         if c["to"] == to_id), None)
        won, atk_remaining, def_remaining = self.resolve_battle(
            attacker, troops, defender, to["troops"],
            frm.get("training", 50.0), to.get("training", 50.0),
            atk_fid=fid, def_fid=defender_faction, def_city=to,
            crossing=crossing)
        if self.economy:
            self._battle_stamina(attacker, won)
            self._battle_stamina(defender, not won)
        if won:
            self.captures += 1
            self.captures_by_faction[fid] += 1
            self.last_capture_turn = self.turn
            to["owner"] = fid
            to["troops"] = atk_remaining
            to["development"] = max(10, to["development"] - 10)
            to["morale"] = max(10, to["morale"] - 20)
            to["cultivation"] = max(10, to.get("cultivation", 55) - 8)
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
        if self.p.get("diplomacy_enabled"):
            self.propose_diplomacy(a, b, "alliance")
            return
        if self.allied(a, b) or not self.factions[b]["alive"]:
            return
        rel = self.relation(a, b)
        if rel < 40:
            return
        self.diplo["alliance_proposals"] += 1
        chance = 30 + rel // 2 + (len(self.cities_of(a)) - len(self.cities_of(b))) * 2
        chance = max(10, min(95, chance))
        if self.rng.randrange(100) < chance:
            self.alliances.add(self.pair_key(a, b))
            self.diplo["alliance_success"] += 1
        else:
            self.add_relation(a, b, -5)

    # ---------- 도시 명령/충성도/사망 (GameState 재현) ----------
    COMMAND_COST = {"develop": 300, "conscript": 300, "search": 300,
                    "pacify": 200, "cultivate": 150}
    COMMAND_STAT = {"develop": "politics", "conscript": "leadership",
                    "search": "intelligence", "pacify": "charm",
                    "cultivate": "politics"}

    def best_officer_for_command(self, city_id, fid, command):
        stat = self.COMMAND_STAT[command]
        best, best_val = None, -1
        for oid, cid in self.officer_city.items():
            if cid != city_id or self.officer_faction.get(oid) != fid:
                continue
            if self.economy and self.illness.get(oid, 0) >= 1:
                continue  # AI는 가벼운 병부터 명령 거부 (과로 방지)
            o = self.officers[oid]
            val = o["stats"][stat] - self.stat_penalty.get(oid, 0)
            if val > best_val:
                best, best_val = o, val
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
        if self.economy and executor is None:
            return False  # 건강한 장수가 없으면 수동 명령 불가 (자동화에 의존해야 함)
        stat = executor["stats"][self.COMMAND_STAT[command]] if executor else 40
        if self.economy and executor:
            stat -= self.stat_penalty.get(executor["id"], 0)
        exec_eff = skill_effects(self.data, executor)
        if executor:
            self.last_active[executor["id"]] = self.turn
            self.add_loyalty(executor["id"], 1)
            if self.economy:
                self._spend_stamina(executor["id"],
                                    self.p["command_stamina_cost"])
        if command == "develop":
            cs["development"] = min(100, cs["development"] + 3 + stat // 20
                                    + exec_eff.get("develop_bonus", 0))
            cs["morale"] = min(100, cs["morale"] + 2)
            if self.economy:
                cs["water_damage"] = max(0, cs["water_damage"] - 15)
        elif command == "conscript":
            cap = self.troop_cap(cs) * 13 // 10
            gain = (300 + stat * 8) * (100 + exec_eff.get("conscript_pct", 0)) // 100
            cs["troops"] = min(cap, cs["troops"] + gain)
            cs["morale"] = max(5, cs["morale"] - 3)
            if self.economy:
                cs["training"] = min(90.0, cs["training"] + 6)  # 수동 훈련 상한 90 > 자동 70
        elif command == "cultivate":
            # 자동 개간 명령 (AI/오토): 상한은 실행 장수 정치 비례.
            # 수동 미니게임은 플레이어 전용이라 시뮬레이터에 없음.
            gain = 4 + stat // 15 + exec_eff.get("develop_bonus", 0) // 2
            cap = self.auto_cap(cs, "cultivation") \
                if self.p.get("auto_cap_by_officer") else 65
            cs["cultivation"] = min(cap, cs.get("cultivation", 55) + gain)
            cs["morale"] = min(100, cs["morale"] + 1)
        elif command == "pacify":
            cs["morale"] = min(100, cs["morale"] + 8 + stat // 10
                               + exec_eff.get("pacify_bonus", 0))
            if self.economy:
                cs["security"] = min(90, cs["security"] + 12)  # 수동 치안은 자동(50)보다 높게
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
            if cs["morale"] < 45 and not (self.economy and cs.get("auto")
                                         and cs["morale"] >= 35):
                command = "pacify"
            elif border and cs["troops"] < self.troop_cap(cs) * 55 // 100:
                command = "conscript"
            elif self.economy and cs.get("cultivation", 55) < 30:
                command = "cultivate"
            elif cs["development"] < 85:
                command = "develop"
            elif officer_count < len(mine) * 3 and self.rng.randrange(100) < 25:
                command = "search"
            else:
                continue
            reserve = self.p["command_reserve"]
            if self.economy:
                # 구독료는 재량 지출보다 우선: 이번 달 예상 구독료를 남겨둠
                reserve += len(mine) * 12 * self.p["auto_cost_scale"]
            if self.units:
                reserve += self.estimated_unit_due(fid)
                reserve += self.estimated_warship_due(fid)
            if f["gold"] < self.COMMAND_COST[command] + reserve:
                break
            if self.execute_city_command(fid, cs["def"]["id"], command):
                commands += 1

        auto_reserve = len(mine) * 12 * self.p["auto_cost_scale"] \
            if self.economy else 0
        if self.units:
            auto_reserve += self.estimated_unit_due(fid)
            auto_reserve += self.estimated_warship_due(fid)
        if f["gold"] > 1000 + auto_reserve:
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

        if f["gold"] > 1500 + auto_reserve and self.rng.randrange(100) < 30:
            free = self.free_officers()
            if free:
                self.try_recruit(fid, free[self.rng.randrange(min(30, len(free)))])

        if self.p.get("diplomacy_enabled"):
            adv = self.advisor_score(fid)
            chance = 45 if adv >= 85 else 30 if adv >= 65 else 15
            if self.rng.randrange(100) < chance:
                for _score, target, kind, pchance in \
                        self.diplomacy_recommendations(fid):
                    if kind == "gift":
                        if self.factions[fid]["gold"] > 1500 + auto_reserve \
                                and self.send_gift(fid, target):
                            break
                        continue
                    if adv < 65 or pchance >= 35:
                        self.propose_diplomacy(fid, target, kind)
                        break
        elif self.rng.randrange(100) < 15:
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
            atk_power = self.effective_power(atk_officer, send, False,
                                             frm.get("training", 50.0), fid=fid)
            for conn in frm["def"].get("connections") or []:
                to = self.cities[conn["to"]]
                if to["owner"] == fid or self.allied(fid, to["owner"]):
                    continue
                if self.p.get("diplomacy_enabled") and \
                        self.has_nonaggression(fid, to["owner"]):
                    continue
                penalty = 1.3 if self.relation(fid, to["owner"]) >= 40 else 1.0
                current_war = False
                if self.p.get("diplomacy_enabled"):
                    current_war = self.at_war(fid, to["owner"])
                    other_wars = len(self.war_enemies(fid)) - \
                        (1 if current_war else 0)
                    if not current_war and other_wars > 0:
                        adv = self.advisor_score(fid)
                        caution = 0.45 if adv >= 85 else \
                            0.3 if adv >= 65 else 0.15
                        penalty *= 1 + caution * other_wars
                def_officer = self.best_officer_in(to["def"]["id"], to["owner"])
                def_power = self.effective_power(def_officer, to["troops"], True,
                                                 to.get("training", 50.0),
                                                 fid=to["owner"])
                ratio = atk_power / max(1.0, def_power)
                if self.economy and frm.get("scout"):
                    ratio *= 1.04  # 정탐 구독: 인접 도시 정보로 공격 판단 정확도 상승
                if self.units and conn.get("crossing") in NAVAL_CROSSINGS:
                    atk_ship = self.warship_effective.get(fid, 0.2)
                    def_ship = self.warship_effective.get(to["owner"], 0.2)
                    ratio *= (1 + (atk_ship - 0.3) * 0.3) / \
                        (1 + (def_ship - 0.3) * 0.3)
                if to["owner"] == "Neutral":
                    ratio *= 1.1
                if current_war:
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
            inc = self.monthly_income(cs)
            if self.economy and cs["owner"] != "Neutral":
                self.eco["income_total"] += inc
                self.eco["upkeep_total"] += upkeep
            owner["gold"] = max(0, owner["gold"] + inc - upkeep)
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
        if self.economy:
            self.process_economy()
        if self.units:
            self.process_units()
        # 다면전 지표는 옛 외교 비교 실험(diplomacy_enabled=0)에서도
        # 같은 기준으로 셉니다. 전쟁 추적 자체는 항상 기록됩니다.
        for fid in self.factions:
            if fid == "Neutral" or not self.factions[fid]["alive"]:
                continue
            wars = len(self.war_enemies(fid))
            self.diplo["max_wars"] = max(self.diplo["max_wars"], wars)
            if wars >= 2:
                self.diplo["multifront_faction_months"] += 1
                if self.p.get("diplomacy_enabled") \
                        and self.advisor_score(fid) < 85:
                    for cs in self.cities_of(fid):
                        cs["morale"] = max(0, cs["morale"] - (wars - 1))
        if self.p.get("diplomacy_enabled"):
            for k in list(self.goodwill):
                self.goodwill[k] -= 1
                if self.goodwill[k] <= 0:
                    del self.goodwill[k]
            self._advisor_cache = {}
        self._process_ai_titles()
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



    # ---------- 새 경제 설계 (유지보수 자동화/기력/병/재해/훈련) ----------
    def _spend_stamina(self, oid, amount):
        self.officer_last_command[oid] = self.turn
        st = self.stamina.get(oid, 100) - amount
        self.stamina[oid] = st
        if st > 0:
            return
        self.stamina[oid] = 0
        ill = self.illness.get(oid, 0)
        if ill == 0 and self.rng.random() < 0.5:
            self.illness[oid] = 1
            self.eco["illness_light"] += 1
        elif ill == 1 and self.rng.random() < 0.4:
            self.illness[oid] = 2
            self.eco["illness_severe"] += 1
        elif ill == 2 and self.rng.random() < 0.5:
            self.stat_penalty[oid] = self.stat_penalty.get(oid, 0) + 2
            self.eco["stat_loss_points"] += 2

    def _battle_stamina(self, officer, won):
        if officer is None:
            return
        oid = officer["id"]
        if oid not in self.officer_faction:
            return
        self._spend_stamina(oid, 15)
        if not won and self.illness.get(oid, 0) >= 2 and self.rng.random() < 0.10:
            fid = self.officer_faction.pop(oid, None)
            self.officer_city.pop(oid, None)
            self.loyalty.pop(oid, None)
            self.dead.add(oid)
            self.deaths += 1
            self.eco["illness_deaths"] += 1
            if fid and self.factions[fid]["ruler"] == oid:
                self._choose_successor(fid)

    def _auto_cost(self, cs, border):
        p = self.p
        cost = (p["auto_security_base"] + cs["development"] * p["auto_security_dev"]
                + p["auto_water_base"]
                + cs["def"]["importance"] * p["auto_water_importance"]
                + cs["troops"] / 1000.0 * p["auto_training_per_1000"]
                + p["auto_cultivation_base"]
                + cs["def"]["importance"] * p["auto_cultivation_importance"]
                + p["auto_commerce_base"]
                + cs["def"]["importance"] * p["auto_commerce_importance"])
        if border:
            cost += p["auto_scout_cost"]
        return cost * p["auto_cost_scale"]

    def process_economy(self):
        """월말: 자동화 구독 결제 -> 치안/치수/훈련/정탐 적용, 도적/재해, 기력 회복."""
        # 1) 세력별 구독 결제 (도시 수+개발도 비례 비용)
        for fid, f in self.factions.items():
            if fid == "Neutral" or not f["alive"]:
                continue
            mine = self.cities_of(fid)
            costs = {}
            for cs in mine:
                border = any(self.cities[c["to"]]["owner"] != fid
                             for c in cs["def"].get("connections") or [])
                costs[cs["def"]["id"]] = (self._auto_cost(cs, border), border)
            total = sum(c for c, _ in costs.values())
            self.eco["auto_cost_due"] += total
            # AI 구독 정책: 자금이 비용+예비금 이상이면 전 도시 구독,
            # 부족하면 중요도 높은 도시부터 부분 구독
            budget = max(0, f["gold"] - 1500)
            paid = 0
            for cs in mine:  # cities_of는 중요도 내림차순
                cost, border = costs[cs["def"]["id"]]
                if budget >= cost:
                    budget -= cost
                    paid += cost
                    cs["auto"] = True
                    cs["scout"] = border
                else:
                    cs["auto"] = False
                    cs["scout"] = False
            f["gold"] -= int(paid)
            self.eco["auto_cost_paid"] += paid
            if paid < total - 1:
                self.eco["auto_unpaid_faction_months"] += 1
            if f["gold"] <= 0:
                self.eco["bankrupt_faction_months"] += 1
        # 2) 도시별 유지보수 효과/사건
        officers_by_city = {}
        for oid, cid in self.officer_city.items():
            officers_by_city.setdefault(cid, []).append(oid)
        for cs in self.cities.values():
            if cs["owner"] == "Neutral":
                continue
            owner = self.factions[cs["owner"]]
            if cs["auto"]:
                # 자동 상한은 담당 장수 능력치 비례 (수동 상한보다 낮거나 근접)
                sec_cap = self.auto_cap(cs, "security", officers_by_city)
                city_might = self.auto_score(cs, "water", officers_by_city)
                if cs["security"] < sec_cap:
                    cs["security"] = min(sec_cap, cs["security"] + 4
                                         + int(city_might) // 34)
                elif cs["security"] > sec_cap:
                    cs["security"] -= 1
                # 치수 복구 속도 상한도 담당 무력/정치 비례
                repair = round(12 + city_might * 0.33) \
                    if self.p.get("auto_cap_by_officer") else 25
                cs["water_damage"] = max(0, cs["water_damage"] - repair)
                cult_cap = self.auto_cap(cs, "cultivation", officers_by_city)
                if cs.get("cultivation", 55) < cult_cap:
                    cs["cultivation"] = min(cult_cap,
                        cs.get("cultivation", 55) + 4)
                elif cs.get("cultivation", 55) > cult_cap:
                    cs["cultivation"] -= 1
                comm_cap = self.auto_cap(cs, "commerce", officers_by_city)
                if cs.get("commerce", 50) < comm_cap:
                    cs["commerce"] = min(comm_cap,
                        cs.get("commerce", 50) + 3)
                elif cs.get("commerce", 50) > comm_cap:
                    cs["commerce"] -= 1
                train_cap = self.auto_cap(cs, "training", officers_by_city)
                if cs["training"] < train_cap:
                    cs["training"] = min(train_cap, cs["training"] + 4)
            else:
                cs["security"] = max(25, cs["security"] - 1)
                cs["water_damage"] = max(0, cs["water_damage"] - 6)
                # AI는 자동개간 구독이 항상 켜져 있어 미납이어도 수치는
                # 유지됩니다(상승만 없음). 플레이어가 구독을 끄면 본체에서
                # 두 달에 -1씩 하락합니다.
            # 훈련치 자연로그 감쇠 (구독 중에도 감쇠와 상승이 상쇄)
            cs["training"] = max(35.0, cs["training"]
                                 - 1.2 * math.log10(cs["training"] / 10.0 + 1))
            # 도적 침입
            if cs["security"] < self.p["bandit_threshold"]:
                chance = (self.p["bandit_threshold"] - cs["security"]) * 1.0
                if self.rng.random() * 100 < chance:
                    self.eco["bandit_events"] += 1
                    defend = 0.35 + cs["troops"] / max(1, self.troop_cap(cs)) * 0.5 \
                        + cs["security"] / 200.0 \
                        + self.auto_score(cs, "water", officers_by_city) / 500.0
                    if self.rng.random() > defend:
                        gold_loss = min(owner["gold"],
                                        100 + cs["development"] * 3)
                        troop_loss = int(cs["troops"] * (0.03 + self.rng.random() * 0.05))
                        owner["gold"] -= gold_loss
                        cs["troops"] -= troop_loss
                        cs["morale"] = max(5, cs["morale"] - 3)
                        cs["development"] = max(10, cs["development"] - 2)
                        cs["cultivation"] = max(10, cs.get("cultivation", 55) - 3)
                        cs["commerce"] = max(10, cs.get("commerce", 50) - 4)
                        self.eco["bandit_success"] += 1
                        self.eco["bandit_gold_loss"] += gold_loss
                        self.eco["bandit_troop_loss"] += troop_loss
            # 재해 (홍수/지진)
            if self.rng.random() * 100 < self.p["disaster_chance"]:
                self.eco["disasters"] += 1
                cs["water_damage"] = min(100, cs["water_damage"]
                                         + 25 + self.rng.randrange(26))
                cs["development"] = max(10, cs["development"] - 2)
                cs["morale"] = max(5, cs["morale"] - 3)
                cs["cultivation"] = max(10, cs.get("cultivation", 55) - 6)
                cs["commerce"] = max(10, cs.get("commerce", 50) - 3)
        # 3) 장수 기력 회복/병 회복
        for oid in list(self.officer_faction.keys()):
            ill = self.illness.get(oid, 0)
            regen = self.p["stamina_regen"] * (0.5 if ill else 1.0)
            if self.officer_last_command.get(oid) == self.turn:
                regen = 0
            cap = 60 if ill >= 2 else 100
            self.stamina[oid] = min(cap, self.stamina.get(oid, 100) + regen)
            if ill == 1 and self.stamina[oid] > 60 and self.rng.random() < 0.3:
                self.illness[oid] = 0
            elif ill == 2 and self.rng.random() < 0.1:
                self.illness[oid] = 1
        # 4) 자금 곡선 기록
        for fid, f in self.factions.items():
            if fid != "Neutral":
                self.gold_peak[fid] = max(self.gold_peak.get(fid, 0), f["gold"])
        if self.turn % 12 == 0:
            self.gold_history.append(
                (self.turn, {fid: f["gold"] for fid, f in self.factions.items()
                             if fid != "Neutral"}))

    # ---------- 병종 비율/유지비 ----------
    def target_comp(self, fid):
        """프리셋 + 상황 조정: 소세력은 수비(궁병/연노), 대세력은 공성 비중 상향."""
        comp = dict(UNIT_PRESETS[self.preset_of[fid]])
        n = len(self.cities_of(fid))
        if n <= 3:
            shift = min(0.05, comp["infantry"])
            comp["infantry"] -= shift
            comp["archer"] += shift / 2
            comp["repeater"] += shift / 2
        elif n >= 30:
            shift = min(0.05, comp["infantry"])
            comp["infantry"] -= shift
            comp["catapult"] += shift / 2
            comp["ram"] += shift / 2
        return comp

    def estimated_unit_due(self, fid):
        if not self.units or fid not in self.preset_of:
            return 0
        total = sum(cs["troops"] for cs in self.cities_of(fid))
        premium = (self.comp_upkeep(fid, self.target_comp(fid))
                   - self.p["upkeep_per_1000"]) * self.p["unit_cost_scale"]
        return max(0.0, total / 1000.0 * premium)

    def _process_warship(self, fid, f):
        """전투용 배 유지비 프리미엄. 부족하면 실제 비율이 줄어든다."""
        target = self.warship_target.get(fid, 0.2)
        due = self.estimated_warship_due(fid)
        self.unit["warship_cost_due"] += due
        if due <= 0:
            self.warship_effective[fid] = target
            return
        budget = max(0, f["gold"] - 500)
        paid = min(due, budget)
        f["gold"] -= int(paid)
        self.unit["warship_cost_paid"] += paid
        self.warship_effective[fid] = target * paid / due

    def process_units(self):
        """월말: 병종 유지비 프리미엄(기본 유지비 25 초과분) 결제.
        돈이 부족하면 고급 병종 비율이 자동으로 보병 쪽으로 다운그레이드."""
        for fid, f in self.factions.items():
            if fid == "Neutral" or not f["alive"]:
                continue
            mine = self.cities_of(fid)
            total_troops = sum(cs["troops"] for cs in mine)
            target = self.target_comp(fid)
            premium = (self.comp_upkeep(fid, target)
                       - self.p["upkeep_per_1000"]) * self.p["unit_cost_scale"]
            due = total_troops / 1000.0 * premium
            self.unit["unit_cost_due"] += due
            if due <= 0:  # 보병형 등 기본보다 싸면 차액 환급
                f["gold"] -= int(due)
                self.unit["unit_cost_rebate"] += -due
                self.comp_of[fid] = target
                self._process_warship(fid, f)
                continue
            budget = max(0, f["gold"] - 500)  # 예비금 유지
            paid = min(due, budget)
            f["gold"] -= int(paid)
            self.unit["unit_cost_paid"] += paid
            if paid >= due - 1:
                self.comp_of[fid] = target
            else:
                factor = paid / due if due else 1.0
                comp = {}
                for u in UNIT_ORDER:
                    comp[u] = target.get(u, 0) * factor
                comp["infantry"] += 1.0 - sum(comp.values())
                self.comp_of[fid] = comp
                self.unit["downgrade_faction_months"] += 1
                self.unit["unit_cost_unpaid"] += due - paid
            self._process_warship(fid, f)
            if f["gold"] <= 0:
                self.unit["bankrupt_faction_months"] += 1
        # 자금 곡선 기록 (economy 꺼진 경우에도 units만으로 기록)
        if not self.economy:
            for fid, f in self.factions.items():
                if fid != "Neutral":
                    self.gold_peak[fid] = max(self.gold_peak.get(fid, 0),
                                              f["gold"])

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

    def _process_ai_titles(self):
        for fid, f in list(self.factions.items()):
            if fid == "Neutral" or not f["alive"]:
                continue
            cities = self.cities_of(fid)
            provinces = {c["def"]["province"] for c in cities}
            if len(provinces) < 2 or len(cities) < 4:
                continue
            if self.title_rank.get(fid, 0) < 2 and \
                    (fid in self.has_seal or fid in self.abdication) \
                    and self.rng.random() < 0.20:
                self.title_rank[fid] = 2
                self.title_stats["title_emperor"] += 1
                self.diplomatic_trust[fid] = max(
                    -100, self.diplomatic_trust[fid] - 15)
                for other in self.factions:
                    if other not in (fid, "Neutral") and \
                            self.factions[other]["alive"]:
                        self.add_relation(fid, other, -15)
            elif self.title_rank.get(fid, 0) < 1 and \
                    self.rng.random() < 0.10:
                self.title_rank[fid] = 1
                self.title_stats["title_king"] += 1
                for other in self.factions:
                    if other not in (fid, "Neutral") and \
                            self.factions[other]["alive"]:
                        self.add_relation(fid, other, -8)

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
            elif kind == "seal" and fid:
                self.has_seal.add(fid)
            elif kind == "abdication" and fid:
                self.abdication.add(fid)
            elif kind in ("title_king", "title_emperor") and fid:
                rank = 1 if kind == "title_king" else 2
                if self.title_rank.get(fid, 0) < rank:
                    self.title_rank[fid] = rank
                    self.title_stats[kind] += 1
            elif kind == "marriage_alliance":
                target = actor if ef.get("target_faction_id") == "player" else \
                    self._resolve_faction(ef.get("target_faction_id"))
                if fid and target and self.factions[fid]["alive"] \
                        and self.factions[target]["alive"]:
                    k = self.pair_key(fid, target)
                    self.alliances.add(k)
                    self.marriage_alliances.add(k)
                    self.title_stats["marriage_alliance_events"] += 1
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
            "eco": dict(sim.eco),
            "unit": dict(sim.unit),
            "diplo": dict(sim.diplo),
            "alliances_final": len(sim.alliances),
            "marriage_alliances_final": len(sim.marriage_alliances),
            "kings": sim.title_stats["title_king"],
            "emperors": sim.title_stats["title_emperor"],
            "marriage_alliance_events":
                sim.title_stats["marriage_alliance_events"],
            "events_fired": sim.events_fired,
            "preset_of": dict(sim.preset_of),
            "captures_by_faction": dict(sim.captures_by_faction),
            "gold_peak": dict(sim.gold_peak),
            "gold_history": sim.gold_history,
            "training_avg": (statistics.mean(
                cs["training"] for cs in sim.cities.values()
                if cs["owner"] != "Neutral") if sim.economy else None),
            "security_avg": (statistics.mean(
                cs["security"] for cs in sim.cities.values()
                if cs["owner"] != "Neutral") if sim.economy else None),
            "cultivation_avg": (statistics.mean(
                cs.get("cultivation", 55) for cs in sim.cities.values()
                if cs["owner"] != "Neutral") if sim.economy else None),
            "commerce_avg": (statistics.mean(
                cs.get("commerce", 50) for cs in sim.cities.values()
                if cs["owner"] != "Neutral") if sim.economy else None),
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
    if runs and runs[0].get("training_avg") is not None:
        eco_keys = ["income_total", "upkeep_total", "auto_cost_due",
                    "auto_cost_paid", "auto_unpaid_faction_months",
                    "bankrupt_faction_months", "bandit_events",
                    "bandit_success", "bandit_gold_loss", "bandit_troop_loss",
                    "disasters", "disaster_income_loss", "illness_light",
                    "illness_severe", "illness_deaths", "stat_loss_points"]
        avg = {k: statistics.mean(r["eco"].get(k, 0) for r in runs)
               for k in eco_keys}
        final_golds = [g for r in runs for g in r["gold"].values()]
        peak_golds = [g for r in runs for g in r["gold_peak"].values()]
        print(f"  [경제] 수입 총합 평균 {avg['income_total']:,.0f}, "
              f"병력유지비 {avg['upkeep_total']:,.0f}, "
              f"자동화 지출 {avg['auto_cost_paid']:,.0f} "
              f"(수입의 {avg['auto_cost_paid'] / max(1, avg['income_total']) * 100:.1f}%, "
              f"청구액 {avg['auto_cost_due']:,.0f})")
        print(f"  [경제] 최종자금 중앙값 {statistics.median(final_golds):,.0f}, "
              f"세력별 최고자금 중앙값 {statistics.median(peak_golds):,.0f}, "
              f"최대 {max(peak_golds):,.0f}, "
              f"미납 세력-월 {avg['auto_unpaid_faction_months']:.0f}, "
              f"자금0 세력-월 {avg['bankrupt_faction_months']:.0f}")
        print(f"  [경제] 도적 침입 {avg['bandit_events']:.0f}회"
              f"(수탈 성공 {avg['bandit_success']:.0f}회, "
              f"자금손실 {avg['bandit_gold_loss']:,.0f}, "
              f"병력손실 {avg['bandit_troop_loss']:,.0f}), "
              f"재해 {avg['disasters']:.0f}회"
              f"(수입손실 {avg['disaster_income_loss']:,.0f})")
        print(f"  [경제] 가벼운 병 {avg['illness_light']:.0f}건, "
              f"심한 병 {avg['illness_severe']:.0f}건, "
              f"병사망 {avg['illness_deaths']:.1f}명, "
              f"영구 능력치 하락 합계 {avg['stat_loss_points']:.0f}점, "
              f"훈련치 평균 {statistics.mean(r['training_avg'] for r in runs):.1f}, "
              f"치안 평균 {statistics.mean(r['security_avg'] for r in runs):.1f}, "
              f"개간수치 평균 {statistics.mean(r['cultivation_avg'] for r in runs):.1f}, "
              f"상업수치 평균 {statistics.mean(r['commerce_avg'] for r in runs):.1f}")
    if runs and runs[0].get("unit"):
        ukeys = ["battles", "rounds", "sieges", "gate_rounds", "gate_broken",
                 "atk_hp_loss_ratio", "def_hp_loss_ratio", "ladder_installed",
                 "ladder_rounds", "wall_troop_losses", "wall_breached",
                 "breach_rounds", "ram_burned", "ram_burn_rounds",
                 "ram_fire_attempts", "ram_fire_stamina",
                 "catapult_crew_losses", "atk_loss_ratio",
                 "def_loss_ratio", "unit_cost_due",
                 "unit_cost_paid", "unit_cost_unpaid", "unit_cost_rebate",
                 "downgrade_faction_months", "bankrupt_faction_months",
                 "naval_battles", "naval_atk_wins", "naval_bridge",
                 "naval_bridge_rounds", "naval_ship_burned",
                 "naval_fire_attempts", "naval_flagship_exposed",
                 "naval_archer_losses", "warship_cost_due",
                 "warship_cost_paid", "arrow_hits", "arrow_deaths",
                 "arrow_grazes", "melee_deaths", "general_arrow_hits",
                 "atk_formation_rounds", "def_formation_rounds",
                 "atk_formation_speed", "def_formation_speed"]
        uavg = {k: statistics.mean(r["unit"].get(k, 0) for r in runs)
                for k in ukeys}
        income = statistics.mean(r["eco"].get("income_total", 0) for r in runs)
        print(f"  [병종] 전투 {uavg['battles']:.0f}회, 평균 {uavg['rounds']/max(1,uavg['battles']):.1f}라운드, "
              f"성문 파괴 {uavg['gate_broken']:.0f}/{uavg['sieges']:.0f}회 "
              f"({uavg['gate_broken']/max(1,uavg['sieges'])*100:.0f}%), "
              f"성문 단계 평균 {uavg['gate_rounds']/max(1,uavg['sieges']):.1f}라운드")
        print(f"  [진형] 완성 라운드 공격측 "
              f"{uavg['atk_formation_rounds']/max(1,uavg['battles']):.1f}, "
              f"수비측 {uavg['def_formation_rounds']/max(1,uavg['battles']):.1f}, "
              f"속도 공격측 {uavg['atk_formation_speed']/max(1,uavg['battles'])*100:.0f}%, "
              f"수비측 {uavg['def_formation_speed']/max(1,uavg['battles'])*100:.0f}%")
        print(f"  [병종] 장수 체력 소모율 공격측 {uavg['atk_hp_loss_ratio']/max(1,uavg['battles'])*100:.0f}%, "
              f"수비측 {uavg['def_hp_loss_ratio']/max(1,uavg['battles'])*100:.0f}%, "
              f"유지비 프리미엄 납부 {uavg['unit_cost_paid']:,.0f} "
              f"(수입의 {uavg['unit_cost_paid']/max(1,income)*100:.1f}%, "
              f"청구 {uavg['unit_cost_due']:,.0f}, 미납 {uavg['unit_cost_unpaid']:,.0f}, "
              f"환급 {uavg['unit_cost_rebate']:,.0f})")
        print(f"  [병종] 사다리 설치 {uavg['ladder_installed']:.0f}/{uavg['sieges']:.0f}회 "
              f"({uavg['ladder_installed']/max(1,uavg['sieges'])*100:.0f}%, "
              f"평균 {uavg['ladder_rounds']/max(1,uavg['ladder_installed']):.1f}라운드), "
              f"성벽 사격 희생 전투당 평균 "
              f"{uavg['wall_troop_losses']/max(1,uavg['battles']):.0f}명, "
              f"병력 손실률 공격측 {uavg['atk_loss_ratio']/max(1,uavg['battles'])*100:.0f}% "
              f"수비측 {uavg['def_loss_ratio']/max(1,uavg['battles'])*100:.0f}%")
        print(f"  [병종] 성벽 붕괴 돌입 {uavg['wall_breached']:.0f}/{uavg['sieges']:.0f}회 "
              f"({uavg['wall_breached']/max(1,uavg['sieges'])*100:.0f}%, "
              f"평균 {uavg['breach_rounds']/max(1,uavg['wall_breached']):.1f}라운드), "
              f"충차 발화 {uavg['ram_burned']:.0f}/{uavg['sieges']:.0f}회 "
              f"({uavg['ram_burned']/max(1,uavg['sieges'])*100:.0f}%, "
              f"평균 {uavg['ram_burn_rounds']/max(1,uavg['ram_burned']):.1f}라운드), "
              f"투석거 운용 병력 희생 전투당 평균 "
              f"{uavg['catapult_crew_losses']/max(1,uavg['battles']):.0f}명, "
              f"화염화살 시도 전투당 평균 "
              f"{uavg['ram_fire_attempts']/max(1,uavg['battles']):.2f}회 "
              f"(기력 {uavg['ram_fire_stamina']/max(1,uavg['battles']):.1f} 소모)")
        if uavg['naval_battles']:
            print(f"  [수전] 전투 {uavg['naval_battles']:.0f}회"
                  f"(전체 {uavg['naval_battles']/max(1,uavg['battles'])*100:.0f}%), "
                  f"공격측 승률 {uavg['naval_atk_wins']/max(1,uavg['naval_battles'])*100:.0f}%, "
                  f"다리 연결 {uavg['naval_bridge']/max(1,uavg['naval_battles'])*100:.0f}%"
                  f"(평균 {uavg['naval_bridge_rounds']/max(1,uavg['naval_bridge']):.1f}라운드), "
                  f"배 발화 {uavg['naval_ship_burned']/max(1,uavg['naval_battles'])*100:.0f}%"
                  f"(화염화살 시도 전투당 {uavg['naval_fire_attempts']/max(1,uavg['naval_battles']):.2f}회), "
                  f"대장선 노출 {uavg['naval_flagship_exposed']/max(1,uavg['naval_battles'])*100:.0f}%, "
                  f"궁병 고지 희생 전투당 {uavg['naval_archer_losses']/max(1,uavg['naval_battles']):.0f}명, "
                  f"배 유지비 납부 {uavg['warship_cost_paid']:,.0f}"
                  f"(수입의 {uavg['warship_cost_paid']/max(1,income)*100:.2f}%)")
        print(f"  [피해원인] 전투당 화살 명중 {uavg['arrow_hits']/max(1,uavg['battles']):.0f}"
              f"(사망 {uavg['arrow_deaths']/max(1,uavg['battles']):.0f}, "
              f"스침 생존 {uavg['arrow_grazes']/max(1,uavg['battles']):.0f}), "
              f"육탄전 사망 {uavg['melee_deaths']/max(1,uavg['battles']):.0f}, "
              f"장수 화살 명중 전투당 {uavg['general_arrow_hits']/max(1,uavg['battles']):.1f}회")
        print(f"  [병종] 다운그레이드 세력-월 {uavg['downgrade_faction_months']:.0f}, "
              f"자금0 세력-월(병종 결제 후) {uavg['bankrupt_faction_months']:.0f}")
    if runs and runs[0].get("diplo") is not None:
        dkeys = ["alliance_proposals", "alliance_success",
                 "nonaggression_proposals", "nonaggression_success",
                 "peace_proposals", "peace_success", "gifts",
                 "nonaggression_broken", "multifront_faction_months",
                 "max_wars"]
        davg = {k: statistics.mean(r["diplo"].get(k, 0) for r in runs)
                for k in dkeys}
        print(f"  [외교] 동맹 제안 {davg['alliance_proposals']:.1f}회"
              f"(성립 {davg['alliance_success']:.1f}, 최종 동맹 "
              f"{statistics.mean(r['alliances_final'] for r in runs):.1f}쌍), "
              f"불가침 {davg['nonaggression_proposals']:.1f}회"
              f"(성립 {davg['nonaggression_success']:.1f}, 파기 "
              f"{davg['nonaggression_broken']:.1f}), "
              f"강화 {davg['peace_proposals']:.1f}회"
              f"(성립 {davg['peace_success']:.1f}), "
              f"선물 {davg['gifts']:.1f}회")
        print(f"  [칭호/이벤트] 역사 이벤트 발동 평균 "
              f"{statistics.mean(r['events_fired'] for r in runs):.1f}개, "
              f"칭왕 평균 {statistics.mean(r['kings'] for r in runs):.1f}회, "
              f"칭제 평균 {statistics.mean(r['emperors'] for r in runs):.1f}회, "
              f"혼인동맹 이벤트 평균 "
              f"{statistics.mean(r['marriage_alliance_events'] for r in runs):.1f}회 "
              f"(최종 혼인동맹 "
              f"{statistics.mean(r['marriage_alliances_final'] for r in runs):.1f}쌍)")
        print(f"  [외교] 다면전(동시전쟁 2+) 세력-월 "
              f"{davg['multifront_faction_months']:.0f}, "
              f"최대 동시전쟁 평균 {davg['max_wars']:.1f}개")
    print(f"  장수 사망 평균 {statistics.mean(r['deaths'] for r in runs):.0f}명, "
          f"이반 평균 {statistics.mean(r['defections'] for r in runs):.1f}명, "
          f"포로 평균 {statistics.mean(r['prisoners'] for r in runs):.0f}명, "
          f"후계 교체 평균 {statistics.mean(r['successions'] for r in runs):.1f}회")


def main():
    ap = argparse.ArgumentParser(description="ThreeDragons 밸런스 시뮬레이터")
    ap.add_argument("--seeds", type=int, default=5)
    ap.add_argument("--turns", type=int, default=240)
    ap.add_argument("--scenario", help="특정 시나리오 id만 실행")
    ap.add_argument("--economy", action="store_true",
                    help="새 경제 설계(유지보수 자동화/기력/병/재해/훈련) 켜기")
    ap.add_argument("--units", action="store_true",
                    help="병종 비율/유지비/성문·장수체력 전투 켜기")
    ap.add_argument("--set", action="append", default=[],
                    help="수치 실험용 key=value (예: ai_attack_ratio=1.05)")
    args = ap.parse_args()

    params = dict(PARAMS)
    if args.economy:
        params["economy_enabled"] = 1
    if args.units:
        params["units_enabled"] = 1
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
    preset_stats = collections.defaultdict(list)
    for scenario in scenarios:
        runs = run_scenario(data, scenario, params,
                            range(1, args.seeds + 1), args.turns)
        report(scenario, runs, args.turns)
        for r in runs:
            for fid, preset in r.get("preset_of", {}).items():
                if fid == "Neutral":
                    continue
                preset_stats[preset].append({
                    "cities": r["final"].get(fid, 0),
                    "gold": r["gold"].get(fid, 0),
                    "captures": r["captures_by_faction"].get(fid, 0),
                    "extinct": fid in r["extinct"],
                })
    if preset_stats:
        print("\n=== 병종 프리셋 종합 (전 시나리오·시드, 배정은 시드마다 회전) ===")
        print("프리셋    표본  최종도시평균  생존율  멸망율  점령평균  최종자금평균")
        for preset in PRESET_ORDER:
            rows = preset_stats.get(preset, [])
            if not rows:
                continue
            print(f"{PRESET_KO[preset]:<8} {len(rows):>4}  "
                  f"{statistics.mean(x['cities'] for x in rows):>10.1f}  "
                  f"{sum(1 for x in rows if x['cities']>0)/len(rows)*100:>5.0f}%  "
                  f"{sum(1 for x in rows if x['extinct'])/len(rows)*100:>5.0f}%  "
                  f"{statistics.mean(x['captures'] for x in rows):>8.1f}  "
                  f"{statistics.mean(x['gold'] for x in rows):>12,.0f}")


if __name__ == "__main__":
    main()
