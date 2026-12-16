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



def hall(d, x, y, w, h, season="summer", night=False, plaque=True,
         roof_col=(77,77,92), pillar=(97,66,41), wall=(224,204,168)):
    """Han-era hall: tiled hip roof, pillars, lattice doors."""
    cx, cy = xy(x, y)
    Wd, Hd = w*S, h*S
    roof_h = min(Hd*0.45, max(14*S, Hd*0.34))
    top = cy-Hd/2; wall_top = top+roof_h; bot = cy+Hd/2
    if night:
        wall=tuple(int(v*.68) for v in wall); pillar=tuple(int(v*.68) for v in pillar)
        roof_col=tuple(int(v*.68) for v in roof_col)
    d.rectangle([cx-Wd/2+8*S, wall_top, cx+Wd/2-8*S, bot], fill=wall)
    pillars=max(1,int(w/64))
    for i in range(pillars+1):
        pxp=cx-Wd/2+10*S+i*(Wd-20*S)/pillars
        d.rectangle([pxp-4*S, wall_top, pxp+4*S, bot], fill=pillar)
    for i in range(pillars):
        bx=cx-Wd/2+14*S+i*(Wd-28*S)/pillars; bw=max(4*S,(Wd-28*S)/pillars-8*S)
        door=(i==pillars//2)
        d.rectangle([bx, wall_top+6*S, bx+bw, bot-4*S],
                    fill=tuple(int(v*.8) for v in pillar) if door else (245,224,173))
        for g in range(1,4):
            d.line([bx+bw*g/4, wall_top+6*S, bx+bw*g/4, bot-4*S], fill=pillar, width=max(1,int(2*S)))
            d.line([bx, wall_top+6*S+(bot-wall_top-10*S)*g/4, bx+bw, wall_top+6*S+(bot-wall_top-10*S)*g/4], fill=pillar, width=max(1,int(2*S)))
    # hip roof + tile lines + ridge
    d.polygon([(cx-Wd/2-6*S,wall_top),(cx+Wd/2+6*S,wall_top),
               (cx+Wd*0.32,top),(cx-Wd*0.32,top)], fill=roof_col)
    d.polygon([(cx-Wd/2-6*S,wall_top),(cx+Wd/2+6*S,wall_top),
               (cx+Wd*0.40,wall_top-roof_h*0.45),(cx-Wd*0.40,wall_top-roof_h*0.45)],
              fill=tuple(int(v*.72) for v in roof_col))
    tiles=max(6,int(w/16))
    for i in range(tiles+1):
        tx=cx-Wd/2+i*Wd/tiles; txx=cx-Wd*0.32+i*Wd*0.64/tiles
        d.line([tx,wall_top,txx,top], fill=tuple(int(v*.72) for v in roof_col), width=max(1,int(2*S)))
    d.rectangle([cx-Wd*0.34,top-5*S,cx+Wd*0.34,top+4*S], fill=tuple(int(v*.72) for v in roof_col))
    if season=="winter":
        d.polygon([(cx-Wd*0.36,top+10*S),(cx+Wd*0.36,top+10*S),(cx+Wd*0.30,top-2*S),(cx-Wd*0.30,top-2*S)], fill=(245,250,255))
    if plaque:
        d.rectangle([cx-26*S,wall_top+4*S,cx+26*S,wall_top+22*S], fill=(51,41,31))
        d.rectangle([cx-22*S,wall_top+8*S,cx+22*S,wall_top+18*S], fill=(235,194,107))

def tree(d,x,y,season):
    cx,cy=xy(x,y)
    d.rectangle([cx-4*S,cy-44*S,cx+4*S,cy],fill=(92,66,46))
    col={"spring":(240,163,189),"autumn":(214,112,46),"winter":(128,112,102)}.get(season,(51,122,61))
    for dx,dy,r in [(0,-62,30),(-18,-48,20),(18,-48,20)]:
        d.ellipse([cx+(dx-r)*S,cy+(dy-r)*S,cx+(dx+r)*S,cy+(dy+r)*S],fill=col)

def draw_building(img, d, b, night, season="summer", player_home=False):
    x, y = b["pos"]; w, h = b["size"]; kind = b["kind"]
    cx0,cy0=xy(x+10,y-h/2+6); d.ellipse([cx0-w*S/2,cy0-14*S,cx0+w*S/2,cy0+14*S],fill=(0,0,0,60))
    rect(d, x, y-h/2+8, w, 16, (133,128,120))  # stone base
    tier = 0 if b["detail"]<=3 else 1 if b["detail"]<=7 else 2
    roof_col=(209,153,51) if kind=="palace" else (77,77,92)
    pillar=(158,56,41) if kind in ("palace","office") or (player_home and kind=="residence") else (97,66,41)
    if kind=="farm":
        plots=max(2,min(15,b["detail"])); rows=1 if plots<=5 else 2 if plots<=10 else 3
        cols=math.ceil(plots/rows); pw,ph=w/cols-6,(h-52)/rows-5
        farm_cols={"spring":((140,199,97),(199,219,115)),"summer":((92,158,66),(158,179,77)),
                   "autumn":((209,158,51),(235,189,71)),"winter":((209,219,224),(173,189,194))}[season]
        for i in range(plots):
            cc,rr=i%cols,i//cols; px=x-w/2+pw/2+3+cc*(pw+6); py=y+(h-52)/2-ph/2-18-rr*(ph+5)
            rect(d,px,py,pw,ph,farm_cols[(cc+rr)%2])
        rect(d,x,y-h/2+22,w-10,7,(77,133,184))  # irrigation
        hall(d,x+w/2-42,y+h/2-28,78,58,season,night,False,(184,148,82),(97,66,41))
        cx,cy=xy(x-w/2+42,y-10)
        d.line([cx,cy+34*S,cx,cy-34*S],fill=(107,77,46),width=max(2,int(4*S)))
        d.line([cx-26*S,cy-8*S,cx+26*S,cy-8*S],fill=(107,77,46),width=max(2,int(4*S)))
        d.ellipse([cx-11*S,cy-52*S,cx+11*S,cy-30*S],fill=(224,194,122))
    elif kind=="houses":
        units=max(2,min(14,b["detail"])); cols=units if units<=5 else 5 if units<=10 else 7
        rows=math.ceil(units/cols)
        for i in range(units):
            c,r=i%cols,i//cols; uw,uh=w/cols,(h-18)/rows
            hall(d,x-w/2+uw/2+c*uw,y+h/2-uh/2-12-r*uh,uw-8,uh-8,season,night,False)
    elif kind=="gate":
        rect(d,x,y-12,w,96,(133,128,120))
        for i in range(10): rect(d,x-w/2+18+i*(w-30)/9,y+42,18,16,(120,115,108))
        cx,cy=xy(x,y-18)
        d.polygon([(cx-42*S,cy+48*S),(cx+42*S,cy+48*S),(cx+42*S,cy-20*S),(cx+20*S,cy-48*S),(cx-20*S,cy-48*S),(cx-42*S,cy-20*S)],fill=(41,31,26))
        hall(d,x,y+h/2-34,164,66,season,night,True,roof_col,(158,56,41))
    elif kind=="landmark":
        for f in range(2+tier):
            wd=190-f*34
            hall(d,x,y-h/2+34+f*46,wd,54,season,night,f==1+tier,roof_col,(158,56,41))
    else:
        if tier>=1:
            hall(d,x-w/2+52,y-8,96,104,season,night,False)
            hall(d,x+w/2-52,y-8,96,104,season,night,False)
        if kind=="residence":
            rect(d,x,y-h/2+24,w,30,(224,204,168))
            rect(d,x,y-h/2+42,w+8,9,roof_col)
            rect(d,x,y-h/2+22,48,42,(158,56,41) if player_home else (97,66,41))
            tree(d,x-w/2+26,y-h/2+58,season); tree(d,x+w/2-26,y-h/2+58,season)
            if player_home:
                for dx in (-42,42):
                    cx,cy=xy(x+dx,y-h/2+58)
                    d.ellipse([cx-14*S,cy-17*S,cx+14*S,cy+17*S],fill=(240,82,46))
                    d.ellipse([cx-7*S,cy-10*S,cx+7*S,cy+10*S],fill=(255,214,107))
        main_w=min(w-16, 220 if tier==0 else 252 if tier==1 else 276)
        main_h=min(h-8, 168 if kind in ("palace","office") else 138 if tier<2 else 158)
        hall(d,x,y-4,main_w,main_h,season,night,True,roof_col,pillar)
        if tier==2 and kind in ("palace","office","academy","tavern"):
            hall(d,x,y+h/2-30,main_w*0.64,60,season,night,True,roof_col,pillar)
        if kind in ("shops","market"):
            for i in range(3+tier*2):
                ax=x-w/2+34+i*(w-68)/max(1,2+tier*2)
                cx,cy=xy(ax,y-h/2+44)
                d.polygon([(cx-26*S,cy),(cx+26*S,cy),(cx+18*S,cy+22*S),(cx-18*S,cy+22*S)],
                          fill=(184,77,56) if i%2==0 else (224,199,148))
                rect(d,ax,y-h/2+24,36,24,(140,102,61))
        elif kind=="tavern":
            for i in range(4+tier):
                cx,cy=xy(x-w/2+52+i*52,y+18)
                d.line([cx,cy-30*S,cx,cy-12*S],fill=(97,66,41),width=max(1,int(3*S)))
                d.ellipse([cx-13*S,cy-12*S,cx+13*S,cy+20*S],fill=(235,77,46))
                d.ellipse([cx-6*S,cy-4*S,cx+6*S,cy+12*S],fill=(255,209,102))
        elif kind=="barracks":
            for i in range(3+tier):
                cx,cy=xy(x-w/2+48+i*82,y-h/2+34)
                d.polygon([(cx-32*S,cy+28*S),(cx+32*S,cy+28*S),(cx,cy-28*S)],fill=(158,148,117))
                d.polygon([(cx,cy-50*S),(cx+26*S,cy-42*S),(cx,cy-34*S)],fill=(158,56,41))
        elif kind=="warehouse":
            for i in range(4+tier*2):
                cx,cy=xy(x-w/2+40+i*42,y-h/2+28)
                d.ellipse([cx-17*S,cy-14*S,cx+17*S,cy+14*S],fill=(189,158,107))
        elif kind=="academy":
            tree(d,x-w/2+24,y-h/2+46,season); tree(d,x+w/2-24,y-h/2+46,season)
    if player_home and kind=="residence":
        cx,cy=xy(x,y)
        d.rounded_rectangle([cx-(w/2+6)*S,cy-(h/2+6)*S,cx+(w/2+6)*S,cy+(h/2+6)*S],
                            radius=10,outline=(255,204,77),width=max(3,int(4*S)))
    label = "★ 내 자택" if (player_home and kind=="residence") else (b["label"] or LABELS[kind])
    text(d, x, y+h/2-18, label, 17, (255, 214, 110), True)


def draw_figure(d, cx, cy, kind, color, scale=1.0, frame=1):
    """Walking full-body figure; silhouette differs by role."""
    u=S*scale; swing=[0,1,0,-1][frame%4]; bob=2*u if frame%2 else 0
    female=kind in ("merchant_female","citizen_female","residence_woman")
    skin=(245,204,158); hair=(41,31,26)
    dark=tuple(int(v*.62) for v in color); light=tuple(min(255,int(v*1.25+30)) for v in color)
    d.ellipse([cx-30*u,cy+52*u,cx+30*u,cy+66*u],fill=(0,0,0,76))
    if kind=="officer":
        d.polygon([(cx-14*u,cy-34*u-bob),(cx+14*u,cy-34*u-bob),(cx+20*u+swing*4*u,cy+30*u),(cx-20*u+swing*4*u,cy+30*u)],fill=(140,41,36))
    if kind=="merchant_male":
        d.rectangle([cx-28*u,cy-16*u-bob,cx-12*u,cy+16*u-bob],fill=(140,107,66))
    if female:
        d.polygon([(cx-12*u,cy-8*u-bob),(cx+12*u,cy-8*u-bob),(cx+18*u+swing*5*u,cy+52*u),(cx-18*u+swing*5*u,cy+52*u)],fill=color)
        d.polygon([(cx-4*u,cy-8*u-bob),(cx+4*u,cy-8*u-bob),(cx+8*u+swing*5*u,cy+52*u),(cx-8*u+swing*5*u,cy+52*u)],fill=light)
        d.rectangle([cx-14*u+swing*7*u,cy+50*u,cx-2*u+swing*7*u,cy+58*u],fill=(77,51,41))
        d.rectangle([cx+2*u-swing*7*u,cy+50*u,cx+14*u-swing*7*u,cy+58*u],fill=(77,51,41))
    else:
        pants=(61,61,77) if kind in ("officer","patrol") else (107,97,87)
        d.line([cx-5*u,cy+8*u-bob,cx-8*u+swing*13*u,cy+50*u],fill=pants,width=max(2,int(11*u)))
        d.line([cx+5*u,cy+8*u-bob,cx+8*u-swing*13*u,cy+50*u],fill=tuple(int(v*.85) for v in pants),width=max(2,int(11*u)))
        d.rectangle([cx-16*u+swing*13*u,cy+48*u,cx+swing*13*u,cy+57*u],fill=(56,41,31))
        d.rectangle([cx-swing*13*u,cy+48*u,cx+16*u-swing*13*u,cy+57*u],fill=(56,41,31))
    d.polygon([(cx-14*u,cy-34*u-bob),(cx+14*u,cy-34*u-bob),(cx+12*u,cy+12*u-bob),(cx-12*u,cy+12*u-bob)],fill=color)
    d.polygon([(cx,cy-34*u-bob),(cx+14*u,cy-34*u-bob),(cx+12*u,cy+12*u-bob),(cx,cy+12*u-bob)],fill=dark)
    d.line([cx-6*u,cy-32*u-bob,cx+4*u,cy-16*u-bob],fill=light,width=max(2,int(5*u)))
    d.rectangle([cx-13*u,cy+2*u-bob,cx+13*u,cy+10*u-bob],fill=(71,51,31))
    d.rectangle([cx-3*u,cy+2*u-bob,cx+4*u,cy+10*u-bob],fill=(235,184,71))
    if kind in ("officer","patrol"):
        for r in range(3):
            for c in range(4):
                col=(158,163,173) if (r+c)%2==0 else (107,112,128)
                d.rectangle([cx+(-11+c*6)*u,cy+(-20+r*7)*u-bob,cx+(-6+c*6)*u,cy+(-15+r*7)*u-bob],fill=col)
    d.line([cx-12*u,cy-30*u-bob,cx-20*u-swing*9*u,cy+2*u-bob],fill=color,width=max(2,int(10*u)))
    d.line([cx+12*u,cy-30*u-bob,cx+20*u+swing*9*u,cy+2*u-bob],fill=dark,width=max(2,int(10*u)))
    d.ellipse([cx-26*u-swing*9*u,cy-4*u-bob,cx-14*u-swing*9*u,cy+8*u-bob],fill=skin)
    d.ellipse([cx+14*u+swing*9*u,cy-4*u-bob,cx+26*u+swing*9*u,cy+8*u-bob],fill=skin)
    if kind=="patrol":
        d.line([cx+26*u,cy-52*u,cx+22*u+swing*4*u,cy+42*u],fill=(115,82,46),width=max(2,int(4*u)))
        d.polygon([(cx+26*u,cy-62*u),(cx+21*u,cy-48*u),(cx+31*u,cy-48*u)],fill=(217,222,230))
        d.ellipse([cx-37*u,cy-24*u-bob,cx-11*u,cy+12*u-bob],fill=(92,107,158))
        d.ellipse([cx-31*u,cy-16*u-bob,cx-17*u,cy+4*u-bob],fill=(199,168,77))
    if kind=="officer":
        d.line([cx+18*u,cy+6*u-bob,cx+30*u+swing*5*u,cy+34*u],fill=(209,214,224),width=max(2,int(5*u)))
    if kind=="merchant_male":
        d.rectangle([cx+14*u,cy-2*u-bob,cx+34*u,cy+12*u-bob],fill=(122,82,41))
        for i in range(4):
            d.ellipse([cx+(17+i*5)*u,cy+2*u-bob,cx+(21+i*5)*u,cy+7*u-bob],fill=(242,204,89))
    if kind=="merchant_female":
        d.polygon([(cx+12*u,cy-2*u-bob),(cx+34*u,cy-2*u-bob),(cx+28*u,cy+20*u-bob),(cx+18*u,cy+20*u-bob)],fill=(158,122,71))
        d.ellipse([cx+13*u,cy-8*u-bob,cx+33*u,cy+2*u-bob],fill=(140,184,89))
    d.ellipse([cx-13*u,cy-58*u-bob,cx+13*u,cy-28*u-bob],fill=skin)
    d.ellipse([cx-7*u,cy-45*u-bob,cx-3*u,cy-39*u-bob],fill=hair)
    d.ellipse([cx+3*u,cy-45*u-bob,cx+7*u,cy-39*u-bob],fill=hair)
    if kind in ("officer","patrol"):
        col=(140,122,77) if kind=="officer" else (87,102,148)
        d.polygon([(cx-15*u,cy-50*u-bob),(cx+15*u,cy-50*u-bob),(cx+10*u,cy-62*u-bob),(cx-10*u,cy-62*u-bob)],fill=col)
        d.rectangle([cx-17*u,cy-53*u-bob,cx+17*u,cy-47*u-bob],fill=(77,71,77))
        if kind=="officer":
            d.line([cx,cy-62*u-bob,cx+8*u+swing*3*u,cy-66*u-bob],fill=(204,51,41),width=max(2,int(6*u)))
    elif kind=="merchant_male":
        d.ellipse([cx-21*u,cy-58*u-bob,cx+21*u,cy-46*u-bob],fill=(184,148,87))
        d.rectangle([cx-9*u,cy-62*u-bob,cx+9*u,cy-52*u-bob],fill=hair)
        d.polygon([(cx-6*u,cy-32*u-bob),(cx+6*u,cy-32*u-bob),(cx,cy-18*u-bob)],fill=hair)
    elif female:
        d.ellipse([cx-14*u,cy-62*u-bob,cx+14*u,cy-44*u-bob],fill=hair)
        d.ellipse([cx-7*u,cy-70*u-bob,cx+7*u,cy-58*u-bob],fill=hair)
        d.line([cx+4*u,cy-64*u-bob,cx+14*u,cy-68*u-bob],fill=(235,184,71),width=max(1,int(3*u)))
        d.rectangle([cx-15*u,cy-40*u-bob,cx-9*u,cy-16*u-bob],fill=hair)
        d.rectangle([cx+9*u,cy-40*u-bob,cx+15*u,cy-16*u-bob],fill=hair)
    else:
        d.ellipse([cx-13*u,cy-62*u-bob,cx+13*u,cy-46*u-bob],fill=hair)
        d.ellipse([cx-6*u,cy-70*u-bob,cx+6*u,cy-60*u-bob],fill=hair)

def token(img, d, x, y, name, oid=None, officer=False, female=False,
          patrol=False, player=False, bubble=None, typ=""):
    cx, cy = xy(x, y)
    frame = (abs(int(x*3+y)) % 4)
    if patrol:
        draw_figure(d,cx,cy,"patrol",(77,97,158),0.60,frame); label=name
    elif officer or player:
        if player:
            d.ellipse([cx-30*S,cy+34*S,cx+30*S,cy+50*S],outline=(115,217,255),width=max(3,int(4*S)))
        draw_figure(d,cx,cy,"officer",(92,110,160) if not player else (70,140,90),0.66,frame)
        label=("★ " if player else "")+name
    else:
        kind=typ or ("merchant_female" if name.startswith("상인") and female else
                     "merchant_male" if name.startswith("상인") else
                     "citizen_female" if female else "citizen_male")
        color={"merchant_male":(184,115,41),"merchant_female":(46,140,128),
               "citizen_female":(199,107,133),"citizen_male":(82,112,158),
               "residence_woman":(204,122,148)}[kind]
        draw_figure(d,cx,cy,kind,color,0.55 if kind=="residence_woman" else 0.62,frame)
        if kind.startswith(("merchant","citizen")):
            merchant=kind.startswith("merchant"); br=int(13*S); bx,by=cx+22*S,cy-34*S
            d.ellipse([bx-br,by-br,bx+br,by+br],fill=(140,82,13) if merchant else (41,71,107),outline="white",width=max(1,int(2*S)))
            d.text((bx,by),"상" if merchant else "민",font=font(14,True),fill="white",anchor="mm")
        label=name
    lw = 46 if name.startswith(("상인", "시민")) else 36
    d.rounded_rectangle([cx-lw*S, cy+44*S, cx+lw*S, cy+64*S], radius=6, fill=(0, 0, 0, 150))
    d.text((cx, cy+54*S), label, font=font(13, officer), fill="white", anchor="mm")
    if bubble:
        # Portrait only inside the dialogue bubble (officers).
        has_portrait = (officer or player) and oid
        pw = 52*S if has_portrait else 0
        tw = max(120, len(bubble)*17) * S + pw
        bx0,bx1=cx-tw/2,cx+tw/2; by0,by1=cy-92*S,cy-50*S
        d.rounded_rectangle([bx0,by0,bx1,by1],radius=10,fill=(255,248,220),outline=(180,140,60),width=max(2,int(2*S)))
        d.polygon([(cx-8*S,by1),(cx+8*S,by1),(cx,by1+10*S)],fill=(255,248,220))
        if has_portrait:
            img.paste(portrait(oid,int(40*S)),(int(bx0+6*S),int(by0+1*S)))
            d=ImageDraw.Draw(img,"RGBA")
            d.rectangle([bx0+6*S,by0+1*S,bx0+46*S,by0+41*S],outline=(180,140,60),width=max(2,int(2*S)))
        d.text((cx+pw/2, cy-71*S), bubble, font=font(15, True), fill=(60,40,20), anchor="mm")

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
        draw_building(img, d, obj, night, season, c.get("player_home", False))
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
                  bubble=obj[6] if len(obj) > 6 else None, typ=typ)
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
         subtitle="개간 90 · 상업 92 · 치안 88 · 훈련 85 · 민심 82 · 순찰 6명 · 걷는 장수·상인·시민 스프라이트 · ★내 자택",
         importance=5, capital=True, template="capital", water=True, seed=11, player_home=True,
         cultivation=90, commerce=92, security=88, training=85,
         development=95, morale=82, troops=12000, landmark="백마사",
         people=[("player", -70, 55, "관우", "guan_yu", 0, "상가를 둘러보자."),
                 ("officer", -402, 55, "조조", "cao_cao", 0, None),
                 ("officer", 402, 55, "순욱", "xun_yu", 0, None),
                 ("officer", -256, -95, "하후돈", "xiahou_dun", 0, None),
                 ("officer", 150, -95, "곽가", "guo_jia", 0, None),
                 ("officer", -150, -218, "장료", "zhang_liao", 0, None),
                 ("officer", 402, -218, "서황", "xu_huang", 0, None)]
                + [("residence_woman", -440, -178, "정실", None, 0, None),
                   ("residence_woman", -398, -178, "측실", None, 0, None),
                   ("residence_woman", -356, -178, "하녀", None, 0, None)]
                + COMMON + PATROLS6),
    dict(title="중도시 · 하내 — 발전도 55",
         subtitle="개간 55 · 상업 52 · 치안 55 · 훈련 50 · 민심 62 · 순찰 4명 · 걷는 장수·상인·시민 스프라이트 · ★내 자택",
         importance=3, capital=False, template="plain", water=True, seed=22, player_home=True,
         cultivation=55, commerce=52, security=55, training=50,
         development=55, morale=62, troops=4500,
         people=[("player", 0, -95, "유비", "liu_bei", 0, "관청 업무를 보자."),
                 ("officer", -402, 55, "장비", "zhang_fei", 0, None),
                 ("officer", 256, 55, "제갈량", "zhuge_liang", 0, None),
                 ("officer", -256, -150, "조운", "zhao_yun", 0, None),
                 ("officer", 402, -95, "미축", "mi_zhu", 0, None)]
                + [("residence_woman", -430, -178, "정실", None, 0, None),
                   ("residence_woman", -382, -178, "하녀", None, 0, None)]
                + COMMON[:7] + PATROLS6[:4]),
    dict(title="소도시 · 삭방 (변경) — 발전도 22",
         subtitle="개간 25 · 상업 20 · 치안 30 · 훈련 35 · 민심 48 · 순찰 3명 · 걷는 장수·상인·시민 스프라이트 · ★내 자택",
         importance=2, capital=False, template="frontier", water=True,
         mountains=True, seed=33, player_home=True, cultivation=25, commerce=20, security=30,
         training=35, development=22, morale=48, troops=1200,
         people=[("player", -180, 55, "마초", "ma_chao", 0, "약탈할까..?"),
                 ("officer", -402, 55, "방덕", "pang_de", 0, None),
                 ("officer", 256, -95, "마대", "ma_dai", 0, None)]
                + [("residence_woman", -412, -178, "정실", None, 0, None)]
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
    _scene["subtitle"] = _months + " · 순찰 4명 · 걷는 장수·상인·시민 스프라이트 · ★내 자택"
    SCENES.append(_scene)

if __name__ == "__main__":
    names = ["city-quarter-large.png", "city-quarter-medium.png",
             "city-quarter-small.png", "city-quarter-spy-day.png",
             "city-quarter-spring.png", "city-quarter-summer.png",
             "city-quarter-autumn.png", "city-quarter-winter.png"]
    for scene, name in zip(SCENES, names):
        render(scene, name)
