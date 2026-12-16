#!/usr/bin/env python3
"""Offline previews of CityQuarterView for README.

This mirrors the slot positions, size formulas, colours, roads, walls and
detail counts in Assets/Scripts/UI/CityQuarterView.cs so the README can show
large/medium/small development states without launching Unity. It is a
layout render, not a Unity screenshot.
"""
import base64
import io
import math
import os
import random

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "docs", "images")
FONT = "/usr/share/fonts/opentype/noto/NotoSansCJK-Regular.ttc"
FONT_BOLD = "/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc"
S = 1.35
W, H = int(1180 * S), int(600 * S) + 92

SLOT_POS = [(0,160),(-402,160),(402,160),(-402,-20),(402,-20),(-150,-20),
            (150,-20),(-402,-160),(402,-160),(-150,-160),(150,-160),(0,-256)]
SLOT_MAX = [(280,170),(260,170),(260,170),(260,110),(260,110),(180,110),
            (180,110),(260,90),(260,90),(180,90),(180,90),(150,52)]

BODY = {
    "farm": (82,133,56), "shops": (148,107,61), "market": (148,107,61),
    "palace": (158,77,61), "office": (115,97,87), "barracks": (102,87,77),
    "warehouse": (128,102,66), "tavern": (133,82,77),
    "academy": (61,107,102), "residence": (117,128,97),
    "landmark": (140,122,77), "gate": (97,117,87), "houses": (133,117,92),
}
LABELS = {"farm":"농지","shops":"상가","palace":"궁전","office":"관청",
          "barracks":"병영","warehouse":"창고","market":"시장 (명품)",
          "tavern":"주점 (만남)","residence":"자택","houses":"민가",
          "academy":"서원 (책·문관)","gate":"성문"}


def font(size, bold=False):
    return ImageFont.truetype(FONT_BOLD if bold else FONT, int(size * S))


def xy(x, y):
    return ((x + 590) * S, 92 + (300 - y) * S)


def rect(d, x, y, w, h, fill, outline=None, width=1):
    cx, cy = xy(x, y)
    d.rectangle([cx-w*S/2, cy-h*S/2, cx+w*S/2, cy+h*S/2],
                fill=fill, outline=outline, width=max(1, int(width*S)))


def text(d, x, y, s, size=16, fill=(255,235,180), bold=False, anchor="mm"):
    cx, cy = xy(x, y)
    d.text((cx, cy), s, font=font(size, bold), fill=fill, anchor=anchor,
           stroke_width=max(1, int(2*S)), stroke_fill=(35,25,15))


def portrait(oid, size):
    path = os.path.join(ROOT, "Assets/Resources/Commercial/Portraits",
                        oid + ".img.b64.txt")
    try:
        raw = base64.b64decode(open(path).read())
        im = Image.open(io.BytesIO(raw)).convert("RGB")
        im.thumbnail((size*2, size*2))
        left = max(0, (im.width-size)//2)
        top = max(0, (im.height-size)//3)
        return im.crop((left, top, left+size, top+size))
    except Exception:
        return Image.new("RGB", (size, size), (90, 80, 70))


def virtual_portrait(pid, size):
    """Actual male_/female_ virtual portrait (120 each in repo)."""
    path = os.path.join(ROOT, "Assets/Resources/Commercial/VirtualPortraits",
                        pid + ".img.b64.txt")
    raw = base64.b64decode(open(path).read())
    im = Image.open(io.BytesIO(raw)).convert("RGB")
    # Centre-top crop (face) then circular mask.
    side = min(im.width, im.height)
    left = (im.width - side)//2
    im = im.crop((left, 0, left+side, side)).resize((size, size))
    mask = Image.new("L", (size, size), 0)
    ImageDraw.Draw(mask).ellipse([0, 0, size, size], fill=255)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    out.paste(im, (0, 0), mask)
    return out


def buildings(c):
    imp, cult, com = c["importance"], c["cultivation"], c["commerce"]
    sec, train, dev = c["security"], c["training"], c["development"]
    morale, troops = c["morale"], c["troops"]
    houses = 3 + dev//12 + imp + morale//25
    raw = [
        (0, "palace" if c["capital"] else "office",
         (min(280, (235 if c["capital"] else 195)+imp*9),
          min(170, (140 if c["capital"] else 115)+imp*6)), imp,
         c.get("landmark_office")),
        (1, "farm", (185+cult*.75, 115+cult*.55), 3+cult//10, None),
        (2, "shops", (185+com*.75, 115+com*.55), 3+com//9, None),
        (3, "barracks", (175+train*.6+min(25, troops//400), 80+train*.3),
         2+train//30, None),
        (4, "warehouse", (170+(com+dev)*.4, 80+dev*.3), 2+dev//34, None),
        (5, "market", (125+com*.55, 75+com*.35), 3+com//12, None),
        (6, "tavern", (120+morale*.45+com*.15, 75+morale*.3),
         2+morale//34, None),
        (7, "residence", (170+imp*14, 70+imp*4), imp, None),
        (8, "houses", (170+dev*.8, 68+dev*.22), houses, None),
        (9, "academy", (130+dev*.5, 62+dev*.22),
         3+dev//14+com//20, None),
        (10, "landmark" if c.get("landmark") else "houses",
         (150+imp*6, 80) if c.get("landmark") else (130+dev*.5, 62+dev*.22),
         1 if c.get("landmark") else max(2, houses-3), c.get("landmark")),
        (11, "gate", (130+sec*.2, 52), 1, None),
    ]
    out = []
    for slot, kind, size, detail, label in raw:
        size = (min(size[0], SLOT_MAX[slot][0]), min(size[1], SLOT_MAX[slot][1]))
        out.append({"slot": slot, "kind": kind, "pos": SLOT_POS[slot],
                    "size": size, "detail": detail, "label": label})
    return out


def draw_building(img, d, b, night, season="summer"):
    x, y = b["pos"]; w, h = b["size"]; kind = b["kind"]
    rect(d, x+10, y-10, w, h*.82, (0, 0, 0, 70))
    col = BODY[kind]
    if night:
        col = tuple(int(v*.62) for v in col)
    rect(d, x, y, w, h, col, (35, 28, 22), 1)
    if kind == "farm":
        plots = max(2, min(15, b["detail"]))
        rows = 1 if plots <= 5 else 2 if plots <= 10 else 3
        cols = math.ceil(plots/rows)
        pw, ph = w/cols-6, (h-52)/rows-5
        for i in range(plots):
            cc, rr = i % cols, i//cols
            px = x-w/2+pw/2+3+cc*(pw+6)
            py = y+(h-52)/2-ph/2-18-rr*(ph+5)
            farm_cols = {"spring": ((140,199,97),(199,219,115)),
                         "summer": ((92,158,66),(158,179,77)),
                         "autumn": ((209,158,51),(235,189,71)),
                         "winter": ((209,219,224),(173,189,194))}[season]
            rect(d, px, py, pw, ph,
                 farm_cols[0] if (cc+rr) % 2 == 0 else farm_cols[1])
    else:
        rect(d, x-8, y+h/2-12, w*.94, 30,
             (217,158,51) if kind == "palace" else (77,66,77))
        if season == "winter":
            rect(d, x-8, y+h/2-4, w*.96, 12, (245,250,255))
        dense = kind in ("shops", "market", "houses", "academy")
        detail = min(14 if dense else 8, b["detail"])
        rows = 1 if not dense or detail <= 5 else 2 if detail <= 10 else 3
        cols = math.ceil(detail/rows)
        for i in range(detail):
            cc, rr = i % cols, i//cols
            cw, ch = (w-24)/cols, (h-56)/rows
            sx = x-w/2+12+cw/2+cc*cw
            sy = y+(h-56)/2-ch/2-16-rr*ch
            if dense:
                rect(d, sx, sy, cw-6, ch-8,
                     [(168,133,92), (148,117,87), (184,148,102)][i % 3])
                rect(d, sx, sy+(ch-8)/2-5, (cw-6)*.92, 10, (77,66,77))
            rect(d, sx, sy-4 if dense else y-h/4,
                 12 if dense else 22, 14 if dense else 28,
                 (255,217,115) if night else (242,230,179))
        if kind in ("palace", "office", "landmark"):
            # Castle silhouette approximating UiTheme.CastleSprite.
            cx, cy = xy(x, y-8); bw, bh = w*.42*S, h*.48*S
            d.rectangle([cx-bw/2, cy-bh/4, cx+bw/2, cy+bh/2],
                        fill=(245,235,205) if kind == "palace" else (225,225,235))
            for dx in (-bw/2, -bw/6, bw/6):
                d.rectangle([cx+dx, cy-bh/2, cx+dx+bw/6, cy+bh/2],
                            fill=(245,235,205) if kind == "palace" else (225,225,235))
            d.rectangle([cx-10*S, cy+bh/8, cx+10*S, cy+bh/2], fill=(80,60,45))
    text(d, x, y+h/2-18, b["label"] or LABELS[kind], 17,
         (255, 214, 110), True)


def token(img, d, x, y, name, oid=None, officer=False, female=False,
          patrol=False, player=False, bubble=None):
    cx, cy = xy(x, y)
    r = int((30 if officer else 27) * S)
    if officer:
        d.rectangle([cx-r-3, cy-r-3, cx+r+3, cy+r+3],
                    fill=(80,190,255) if player else (230,180,70))
        img.paste(portrait(oid, r*2), (int(cx-r), int(cy-r)))
        d.rectangle([cx-r-3, cy-r-3, cx+r+3, cy+r+3],
                    outline=(255,230,150), width=max(2, int(2*S)))
        label = ("★ " if player else "") + name
    elif patrol:
        d.ellipse([cx-r, cy-r, cx+r, cy+r], fill=(77,97,158),
                  outline=(190,215,255), width=max(2, int(2*S)))
        d.text((cx, cy), "巡", font=font(24, True), fill="white", anchor="mm")
        label = name
    else:
        # Civilian roles: merchant=amber ring + 상 badge,
        # citizen female=pink, citizen male=blue; all use the
        # actual virtual-portrait face (male_/female_ pools).
        merchant = name.startswith("상인")
        ring = (235,168,46) if merchant else \
            (217,115,140) if female else (89,140,204)
        d.ellipse([cx-r-3, cy-r-3, cx+r+3, cy+r+3], fill=ring,
                  outline="white", width=max(2, int(2*S)))
        if oid:
            img.alpha_composite(virtual_portrait(oid, r*2),
                                (int(cx-r), int(cy-r)))
            d = ImageDraw.Draw(img, "RGBA")
        br = int(13*S)
        bx, by = cx+r-2, cy-r+2
        d.ellipse([bx-br, by-br, bx+br, by+br],
                  fill=(140,82,13) if merchant else (41,71,107),
                  outline="white", width=max(1, int(2*S)))
        d.text((bx, by), "상" if merchant else "민",
               font=font(14, True), fill="white", anchor="mm")
        label = name
    lw = 58 if name.startswith(("상인", "시민")) else 42
    d.rounded_rectangle([cx-lw*S, cy+r+2, cx+lw*S, cy+r+24*S], radius=6,
                        fill=(0, 0, 0, 150))
    d.text((cx, cy+r+13*S), label, font=font(13, officer),
           fill="white", anchor="mm")
    if bubble:
        tw = max(120, len(bubble)*17) * S
        d.rounded_rectangle([cx-tw/2, cy-r-48*S, cx+tw/2, cy-r-12*S],
                            radius=10, fill=(255,248,220), outline=(180,140,60),
                            width=max(2, int(2*S)))
        d.polygon([(cx-8*S, cy-r-12*S), (cx+8*S, cy-r-12*S),
                   (cx, cy-r-2*S)], fill=(255,248,220))
        d.text((cx, cy-r-30*S), bubble, font=font(15, True),
               fill=(60,40,20), anchor="mm")


def render(c, filename):
    night = c.get("night", False)
    ground = {"capital": (71,102,61), "plain": (71,102,61),
              "frontier": (97,92,66)}[c["template"]]
    season = c.get("season", "summer")
    ground = {"spring": (107,158,87), "summer": ground,
              "autumn": (148,107,56), "winter": (199,209,219)}[season]
    if night:
        ground = tuple(int(v*.48) for v in ground)
    img = Image.new("RGBA", (W, H), ground + (255,))
    d = ImageDraw.Draw(img, "RGBA")
    d.rectangle([0, 0, W, 92], fill=(28, 24, 30, 255))
    d.text((28, 18), c["title"], font=font(27, True), fill=(255,220,140))
    d.text((28, 58), c["subtitle"], font=font(17), fill=(225,225,225))

    # Terrain, roads (same corridors as DrawRoads).
    if c.get("water"):
        rect(d, 0, -290, 1180, 20, (41,97,158,220))
        for i in range(14):
            cx, cy = xy(-540+i*82, -294+(i % 3)*6)
            d.arc([cx-22*S, cy-5*S, cx+22*S, cy+5*S], 0, 180,
                  fill=(153,217,255,160), width=max(2, int(2*S)))
    if c.get("mountains"):
        for i in range(7):
            cx, cy = xy(-520+i*170, 254)
            d.polygon([(cx-42*S, cy+30*S), (cx, cy-42*S), (cx+42*S, cy+30*S)],
                      fill=(115,110,102,235))
    rng = random.Random(c["seed"])
    for _ in range(16):
        cx, cy = xy(rng.randint(-560, 560), rng.randint(-270, 270))
        tree_col = {"spring": (235,158,184,220), "summer": (41,107,51,170),
                    "autumn": (209,107,41,220), "winter": (115,97,87,220)}[season]
        d.ellipse([cx-15*S, cy-15*S, cx+15*S, cy+15*S], fill=tree_col)
    road = (133,112,79,120 if night else 175)
    for y in (262, 55, -95, -218):
        rect(d, 0, y, 1140, 30, road)
    for x in (-545, -256, 256, 545):
        rect(d, x, 22, 30, 510, road)
    rect(d, 0, -80, 64, 300, road)

    entities = []
    for b in buildings(c):
        entities.append((b["pos"][1], "building", b))
    for p in c["people"]:
        entities.append((p[2], "person", p))
    for _, kind, obj in sorted([e for e in entities if e[1]=="building"], key=lambda e: -e[0]):
        draw_building(img, d, obj, night, season)
    # Patrol range: faint in daytime city view, flashlight cone at night.
    # Drawn over buildings but under people so range remains readable.
    overlay = Image.new("RGBA", img.size, (0,0,0,0))
    od = ImageDraw.Draw(overlay, "RGBA")
    for p in c["people"]:
        if p[0] == "patrol":
            cx, cy = xy(p[1], p[2]); ang = math.radians(p[5])
            pts = [(cx, cy)]
            for da in range(-24, 25, 6):
                a = ang + math.radians(da)
                pts.append((cx+math.cos(a)*185*S, cy-math.sin(a)*185*S))
            od.polygon(pts, fill=(255,230,115,105 if night else 52))
            od.line([pts[0], pts[1]], fill=(255,240,170,150 if night else 90), width=max(1,int(2*S)))
            od.line([pts[0], pts[-1]], fill=(255,240,170,150 if night else 90), width=max(1,int(2*S)))
    img.alpha_composite(overlay)
    d = ImageDraw.Draw(img, "RGBA")
    for _, kind, obj in sorted([e for e in entities if e[1]=="person"], key=lambda e: -e[0]):
        if False:
            pass
        else:
            typ, x, y, name, oid = obj[:5]
            token(img, d, x, y, name, oid, officer=typ in ("officer", "player"),
                  female=typ.endswith("female"), patrol=(typ == "patrol"),
                  player=(typ == "player"),
                  bubble=obj[6] if len(obj) > 6 else None)
            if typ == "player":
                # Player token uses officer portrait frame too.
                pass

    if season != "summer":
        pcol = {"spring": (255,199,219,220), "autumn": (242,140,46,220),
                "winter": (255,255,255,240)}[season]
        for _ in range(90):
            px, py = rng.randint(0, W), rng.randint(92, H)
            d.ellipse([px, py, px+7, py+5], fill=pcol)
    wall_t = 8 + c["security"]*.14
    wall = (112,102,92,240)
    rect(d, 0, 300-wall_t/2, 1180, wall_t, wall)
    rect(d, -590+wall_t/2, 0, wall_t, 600, wall)
    rect(d, 590-wall_t/2, 0, wall_t, 600, wall)
    if wall_t >= 14:
        for i in range(5):
            rect(d, -480+i*240, 286, 34, 34, (92,82,71))
    if night:
        for _ in range(35):
            x, y = rng.randint(0, W), rng.randint(92, H)
            d.ellipse([x, y, x+3, y+3], fill=(210,225,255,180))
        text(d, 0, -282, "도시 밖 출구 ▼", 17, (170,220,255), True)
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, filename)
    img.convert("RGB").save(path, quality=92)
    print(path)


COMMON = [
    # 상인 남녀 각 1명(상가↔시장) + 시민 남 3·여 3(민가↔상가).
    # 포트레잇은 가상 풀 male_/female_ 01~120 실제 얼굴.
    ("merchant_male", 256, -40, "상인 왕복", "male_07", 0, None),
    ("merchant_female", 330, 55, "상인 이옥", "female_12", 0, "도와주세요!"),
    ("citizen_female", -256, -150, "시민 장란", "female_23", 0, None),
    ("citizen_male", -180, 55, "시민 조평", "male_31", 0, None),
    ("citizen_female", -500, -150, "시민 손영", "female_45", 0, None),
    ("citizen_male", 545, -95, "시민 주창", "male_52", 0, None),
    ("citizen_female", 80, -218, "시민 오연", "female_68", 0, None),
    ("citizen_male", -80, -95, "시민 정량", "male_84", 0, None),
]
PATROLS6 = [
    ("patrol", -256, 220, "순찰병", None, 0, None),
    ("patrol", 256, 220, "순찰병", None, 180, None),
    ("patrol", -520, 120, "순찰병", None, -70, None),
    ("patrol", 520, 120, "순찰병", None, 230, None),
    ("patrol", -256, 55, "순찰병", None, 0, None),
    ("patrol", 256, 55, "순찰병", None, 180, None),
]

SCENES = [
    dict(title="대도시 · 낙양 (수도) — 발전도 95",
         subtitle="개간 90 · 상업 92 · 치안 88 · 훈련 85 · 민심 82 · 순찰 6명 · 장수·상인(상 배지)·시민 남녀(민 배지) 활보",
         importance=5, capital=True, template="capital", water=True, seed=11,
         cultivation=90, commerce=92, security=88, training=85,
         development=95, morale=82, troops=12000, landmark="백마사",
         people=[("player", -70, 55, "관우", "guan_yu", 0, "상가를 둘러보자."),
                 ("officer", -402, 55, "조조", "cao_cao", 0, None),
                 ("officer", 402, 55, "순욱", "xun_yu", 0, None),
                 ("officer", -256, -95, "하후돈", "xiahou_dun", 0, None),
                 ("officer", 150, -95, "곽가", "guo_jia", 0, None),
                 ("officer", -150, -218, "장료", "zhang_liao", 0, None),
                 ("officer", 402, -218, "서황", "xu_huang", 0, None)]
                + COMMON + PATROLS6),
    dict(title="중도시 · 하내 — 발전도 55",
         subtitle="개간 55 · 상업 52 · 치안 55 · 훈련 50 · 민심 62 · 순찰 4명 · 장수·상인(상 배지)·시민 남녀(민 배지) 활보",
         importance=3, capital=False, template="plain", water=True, seed=22,
         cultivation=55, commerce=52, security=55, training=50,
         development=55, morale=62, troops=4500,
         people=[("player", 0, -95, "유비", "liu_bei", 0, "관청 업무를 보자."),
                 ("officer", -402, 55, "장비", "zhang_fei", 0, None),
                 ("officer", 256, 55, "제갈량", "zhuge_liang", 0, None),
                 ("officer", -256, -150, "조운", "zhao_yun", 0, None),
                 ("officer", 402, -95, "미축", "mi_zhu", 0, None)]
                + COMMON[:7] + PATROLS6[:4]),
    dict(title="소도시 · 삭방 (변경) — 발전도 22",
         subtitle="개간 25 · 상업 20 · 치안 30 · 훈련 35 · 민심 48 · 순찰 3명 · 장수·상인(상 배지)·시민 남녀(민 배지) 활보",
         importance=2, capital=False, template="frontier", water=True,
         mountains=True, seed=33, cultivation=25, commerce=20, security=30,
         training=35, development=22, morale=48, troops=1200,
         people=[("player", -180, 55, "마초", "ma_chao", 0, "약탈할까..?"),
                 ("officer", -402, 55, "방덕", "pang_de", 0, None),
                 ("officer", 256, -95, "마대", "ma_dai", 0, None)]
                + COMMON[:6] + PATROLS6[:3]),
    dict(title="계략·첩보 · 허창 잠입 (낮) — 발전도 88",
         subtitle="농지 → 상가 → 궁전 순차 조사 · 순찰 부채꼴 감시 · 도시 명령 UI 없음 · 출구 탈출",
         importance=5, capital=True, template="capital", seed=44, night=False,
         cultivation=82, commerce=86, security=90, training=80,
         development=88, morale=75, troops=10000, landmark="허창 궁궐",
         people=[("player", 300, 55, "첩자", "jia_xu", 0, "상가 조사 중…"),
                 ("patrol", -256, 220, "순찰병", None, -35, None),
                 ("patrol", 256, 220, "순찰병", None, 215, None),
                 ("patrol", -520, 120, "순찰병", None, -70, None),
                 ("patrol", 520, 160, "순찰병", None, 230, None),
                 ("patrol", -256, 55, "순찰병", None, 0, None),
                 ("patrol", 430, 55, "순찰병", None, 180, "거기 누구냐!")]),
]

import copy
for _season, _label, _months in [
        ("spring", "봄", "3~5월 · 꽃잎·연둣빛 농지"),
        ("summer", "여름", "6~8월 · 짙은 녹음"),
        ("autumn", "가을", "9~11월 · 황금 농지·단풍·낙엽"),
        ("winter", "겨울", "12~2월 · 눈 덮인 지붕·농지")]:
    _scene = copy.deepcopy(SCENES[1])
    _scene["season"] = _season
    _scene["title"] = f"계절 · 하내 {_label} — 발전도 55"
    _scene["subtitle"] = _months + " · 순찰 4명 · 장수·상인(상 배지)·시민 남녀(민 배지) 활보"
    SCENES.append(_scene)

if __name__ == "__main__":
    names = ["city-quarter-large.png", "city-quarter-medium.png",
             "city-quarter-small.png", "city-quarter-spy-day.png",
             "city-quarter-spring.png", "city-quarter-summer.png",
             "city-quarter-autumn.png", "city-quarter-winter.png"]
    for scene, name in zip(SCENES, names):
        render(scene, name)
