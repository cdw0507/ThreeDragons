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
        (7, "residence", (min(170+imp*14,
                               min(280,(235 if c["capital"] else 195)+imp*9)-28),
                          min(70+imp*4,
                              min(170,(140 if c["capital"] else 115)+imp*6)-30)),
         imp, None),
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
    # 플레이어 자택 = 직급 크기: 하위(계급0~1)는 민가와 같은
    # 크기, 오를수록 커지되 관청/궁전보다 항상 작음.
    if c.get("player_home"):
        rank = c.get("home_rank", 1)  # 6=군주
        scale = 1.20 if rank >= 6 else 1.0 if rank <= 1 else \
            1.04 if rank == 2 else 1.08 if rank == 3 else \
            1.12 if rank == 4 else 1.16
        office = out[0]["size"]; houses = out[8]["size"]
        res = out[7]
        res["size"] = (min(SLOT_MAX[7][0], houses[0]*scale, office[0]-28),
                       min(SLOT_MAX[7][1], houses[1]*scale, office[1]-30))
        res["detail"] = 9 if rank >= 6 else 2 if rank <= 1 else \
            4 if rank == 2 else 5 if rank == 3 else 7 if rank == 4 else 8
    return out


def house_unit_rects(detail):
    """CityQuarterView.HouseUnitRects와 동일: 소/중/대 혼합.
    (x, y, w, h, tier) 건물 내부 비율, y는 아래 기준."""
    units = max(3, min(5, detail))
    pattern = [2, 0, 1, 2, 0]
    rows = 1
    rects = []
    idx = 0
    for r in range(rows):
        in_row = (units + rows - 1)//rows if r == 0 else \
            units - (units + rows - 1)//rows
        if in_row <= 0:
            continue
        weights = [0.60 if pattern[(idx+i) % 5] == 0 else
                   1.0 if pattern[(idx+i) % 5] == 1 else 1.70
                   for i in range(in_row)]
        row_h = 0.80/rows
        row_bottom = 0.08 + (rows-1-r)*row_h
        x = 0.04
        avail = 0.92 - 0.012*(in_row-1)
        for i in range(in_row):
            t = pattern[idx % 5]
            w = avail*weights[i]/sum(weights)
            h = row_h*(0.52 if t == 0 else 0.78 if t == 1 else 1.08)
            rects.append((x, row_bottom, w, h, t))
            x += w + 0.012
            idx += 1
    return rects




def hall(d, x, y, w, h, season="summer", night=False, plaque=True,
         roof_col=(86,90,98), pillar=(97,66,41), wall=(232,220,196)):
    """KOEI ROTK8-remake-like city hall: dense grey tile roof seen from
    above-front (two roof planes + side wall), muted plaster, dark timber.
    Not a flat front elevation."""
    cx, cy = xy(x, y)
    Wd, Hd = w*S, h*S
    # isometric depth offset (side wall / roof thickness)
    dx, dy = Wd*0.16, Hd*0.16
    roof_h = min(Hd*0.52, max(16*S, Hd*0.42))
    top = cy-Hd/2; wall_top = top+roof_h; bot = cy+Hd/2
    if night:
        wall=tuple(int(v*.68) for v in wall); pillar=tuple(int(v*.68) for v in pillar)
        roof_col=tuple(int(v*.68) for v in roof_col)
    inset=min(8*S, Wd*0.16)
    roof_dark=tuple(int(v*.62) for v in roof_col)
    roof_lite=tuple(min(255,int(v*1.18)) for v in roof_col)
    side=tuple(int(v*.78) for v in wall)
    # side wall (right, in shade)
    d.polygon([(cx+Wd/2-inset,wall_top),(cx+Wd/2-inset+dx,wall_top-dy),
               (cx+Wd/2-inset+dx,bot-dy),(cx+Wd/2-inset,bot)], fill=side)
    for i in range(1,4):
        t=i/4
        d.line([cx+Wd/2-inset+dx*t,wall_top-dy*t,cx+Wd/2-inset+dx*t,bot-dy*t],
               fill=pillar,width=max(1,int(2*S)))
    # front wall with subtle plaster shading bands
    inset=min(inset, Wd*0.16)
    d.rectangle([cx-Wd/2+inset, wall_top, cx+Wd/2-inset, bot], fill=wall)
    d.rectangle([cx-Wd/2+inset, bot-Hd*0.10, cx+Wd/2-inset, bot],
                fill=tuple(int(v*.88) for v in wall))
    pillars=max(1,int(w/58))
    for i in range(pillars+1):
        pxp=cx-Wd/2+inset*1.25+i*(Wd-20*S)/pillars
        d.rectangle([pxp-3.5*S, wall_top, pxp+3.5*S, bot], fill=pillar)
    # beam under eaves
    d.rectangle([cx-Wd/2+inset*0.75, wall_top, cx+Wd/2-inset*0.75, wall_top+inset*0.75], fill=pillar)
    for i in range(pillars):
        bx=cx-Wd/2+14*S+i*(Wd-28*S)/pillars; bw=max(4*S,(Wd-28*S)/pillars-inset)
        door=(i==pillars//2)
        wy0=wall_top+min(inset*1.25,Hd*0.18); wy1=max(wy0+4*S,bot-4*S)
        if door:
            d.rectangle([bx,wy0,bx+bw,wy1],fill=tuple(int(v*.72) for v in pillar))
            d.line([bx+bw/2,wy0,bx+bw/2,wy1],fill=pillar,width=max(1,int(2*S)))
            for gx in (0.25,0.75):
                d.ellipse([bx+bw*gx-3*S,(wy0+wy1)/2-3*S,bx+bw*gx+3*S,(wy0+wy1)/2+3*S],
                          outline=(210,175,95),width=max(1,int(2*S)))
        else:
            # paper window, smaller than before, lattice
            wh=(wy1-wy0)*0.62
            d.rectangle([bx,wy0,bx+bw,wy0+wh],fill=(246,232,196))
            for g in range(1,4):
                d.line([bx+bw*g/4,wy0,bx+bw*g/4,wy0+wh],fill=pillar,width=max(1,int(1.6*S)))
            for g in range(1,3):
                d.line([bx,wy0+wh*g/3,bx+bw,wy0+wh*g/3],fill=pillar,width=max(1,int(1.6*S)))
            d.rectangle([bx,wy0+wh,bx+bw,wy1],fill=tuple(int(v*.93) for v in wall))
    # roof: back plane (lighter) + front plane (grey tiles) + side plane
    ridge_y=top; ridge_l=cx-Wd*0.30; ridge_r=cx+Wd*0.30
    eave_l=cx-Wd/2-inset*1.25; eave_r=cx+Wd/2-2*S
    # side roof plane
    d.polygon([(eave_r,wall_top),(eave_r+dx,wall_top-dy),
               (ridge_r+dx,ridge_y-dy),(ridge_r,ridge_y)], fill=roof_dark)
    # front roof plane with upturned eave corners
    d.polygon([(eave_l,wall_top-inset*0.75),(eave_l+14*S,wall_top+2*S),
               (eave_r-inset,wall_top+2*S),(eave_r+4*S,wall_top-inset),
               (ridge_r,ridge_y),(ridge_l,ridge_y)], fill=roof_col)
    # tile rows (horizontal) + tile ribs (vertical, converging)
    for r in range(1,5):
        t=r/5
        yy=wall_top+(ridge_y-wall_top)*t
        xl=eave_l+(ridge_l-eave_l)*t; xr=eave_r+(ridge_r-eave_r)*t
        d.line([xl,yy,xr,yy],fill=roof_dark,width=max(1,int(1.6*S)))
    tiles=max(8,int(w/13))
    for i in range(tiles+1):
        t=i/tiles
        tx=eave_l+(eave_r-eave_l)*t; txx=ridge_l+(ridge_r-ridge_l)*t
        d.line([tx,wall_top,txx,ridge_y],fill=roof_dark,width=max(1,int(1.4*S)))
        if i%2==0:
            d.line([tx+3*S,wall_top,txx+3*S,ridge_y],fill=roof_lite,width=max(1,int(1.2*S)))
    # ridge beam + end ornaments
    d.line([ridge_l-inset*0.75,ridge_y,ridge_r+inset*0.75,ridge_y],fill=roof_dark,width=max(2,int(inset*0.75)))
    d.line([ridge_r,ridge_y,ridge_r+dx,ridge_y-dy],fill=roof_dark,width=max(2,int(5*S)))
    for ex in (ridge_l-inset*0.75,ridge_r+inset*0.75):
        d.polygon([(ex,ridge_y+2*S),(ex,ridge_y-9*S),(ex+ (inset if ex< cx else -inset),ridge_y+2*S)],fill=roof_dark)
    # eave shadow
    d.rectangle([cx-Wd/2+inset*0.75,wall_top+2*S,cx+Wd/2-inset*0.75,wall_top+9*S],fill=(0,0,0,55))
    if season=="winter":
        d.polygon([(ridge_l-14*S,ridge_y+12*S),(ridge_r+14*S,ridge_y+12*S),
                   (ridge_r,ridge_y-3*S),(ridge_l,ridge_y-3*S)],fill=(245,250,255,235))
    if plaque and w>90:
        d.rectangle([cx-24*S,wall_top+inset,cx+24*S,wall_top+24*S],fill=(51,41,31))
        d.rectangle([cx-20*S,wall_top+11*S,cx+20*S,wall_top+21*S],fill=(235,194,107))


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
    roof_col=(64,68,82) if kind=="palace" else (86,90,98)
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
        # 소·중·대 민가가 섞인 동네 (게임과 같은 배치)
        for fx,fy,fw,fh,tier_u in house_unit_rects(b["detail"]):
            hall(d,x+(fx+fw/2-.5)*w,y+(fy+fh/2-.5)*h,
                 fw*w-4,fh*h-4,season,night,tier_u==2)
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
    elif kind=="residence" and b["detail"]<=2:
        # 하위직급 자택: 민가 한 채와 같은 모습·크기
        hall(d,x,y-2,w-24,h-10,season,night,player_home,roof_col,pillar)
        rect(d,x,y-h/2+14,w,16,(224,204,168))
        rect(d,x,y-h/2+24,w+8,7,roof_col)
        tree(d,x-w/2+26,y-h/2+40,season)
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
    """Human-proportioned walking figure (~6 heads tall): small head with
    hair/hat, neck, tapered robe with folds, bent arms in wide sleeves,
    thigh+shin legs and pointed shoes. Roles differ by silhouette."""
    u=S*scale; swing=[0,1,0,-1][frame%4]; bob=(1.6*u if frame%2 else 0)
    female=kind in ("merchant_female","citizen_female","residence_woman")
    skin=(242,198,152); skin_sh=(214,164,118); hair=(38,29,24)
    dark=tuple(int(v*.60) for v in color); light=tuple(min(255,int(v*1.22+26)) for v in color)
    outline=tuple(int(v*.42) for v in color)
    # ground shadow
    d.ellipse([cx-17*u,cy+56*u,cx+17*u,cy+65*u],fill=(0,0,0,70))
    hip_y=cy+16*u-bob; shoulder_y=cy-30*u-bob
    # cape behind officer / pack behind merchant
    if kind=="officer":
        d.polygon([(cx-11*u,shoulder_y),(cx+11*u,shoulder_y),
                   (cx+16*u+swing*5*u,cy+44*u),(cx-16*u+swing*5*u,cy+44*u)],
                  fill=(128,38,34),outline=(84,24,22))
    if kind=="merchant_male":
        d.rounded_rectangle([cx-24*u,cy-22*u-bob,cx-11*u,cy+10*u-bob],radius=2.5*u,
                            fill=(146,112,70),outline=(96,72,42),width=max(1,int(1.6*u)))
        d.line([cx-24*u,cy-8*u-bob,cx-11*u,cy-8*u-bob],fill=(96,72,42),width=max(1,int(2*u)))
    # legs: thigh + shin with knee, pointed shoes (skirt for women)
    shoe=(52,38,30)
    if female:
        # long skirt/robe hem swaying, feet peeking alternately
        d.polygon([(cx-10*u,hip_y-4*u),(cx+10*u,hip_y-4*u),
                   (cx+15*u+swing*4*u,cy+54*u),(cx-15*u+swing*4*u,cy+54*u)],
                  fill=color,outline=outline)
        for fx in (-9,-3,3,9):
            d.line([cx+fx*u,hip_y,cx+(fx*1.35+swing*4)*u,cy+52*u],
                   fill=dark,width=max(1,int(1.4*u)))
        d.polygon([(cx-12*u+swing*8*u,cy+58*u),(cx-2*u+swing*8*u,cy+58*u),
                   (cx-4*u+swing*8*u,cy+52*u),(cx-10*u+swing*8*u,cy+52*u)],fill=shoe)
        d.polygon([(cx+2*u-swing*8*u,cy+58*u),(cx+13*u-swing*8*u,cy+58*u),
                   (cx+11*u-swing*8*u,cy+52*u),(cx+4*u-swing*8*u,cy+52*u)],fill=shoe)
    else:
        pants=(58,60,72) if kind in ("officer","patrol") else (104,94,82)
        pants_sh=tuple(int(v*.78) for v in pants)
        for side,ph,col in ((-1,swing,pants),(1,-swing,pants_sh)):
            hipx=cx+side*5*u
            kneex=cx+side*6*u+ph*7*u; kneey=cy+36*u
            footx=cx+side*7*u+ph*13*u; footy=cy+56*u-(3*u if ph>0 else 0)
            d.line([hipx,hip_y,kneex,kneey],fill=col,width=max(2,int(8.5*u)))
            d.line([kneex,kneey,footx,footy],fill=col,width=max(2,int(6.5*u)))
            # leg wrap + pointed shoe
            d.line([kneex,kneey+8*u,footx,footy-4*u],fill=tuple(int(v*.65) for v in col),
                   width=max(1,int(2*u)))
            d.polygon([(footx-6*u,footy+3*u),(footx+9*u,footy+3*u),
                       (footx+6*u,footy-3*u),(footx-4*u,footy-3*u)],fill=shoe)
    # torso: tapered robe, shoulders narrower than old icon, fold shading
    d.polygon([(cx-12*u,shoulder_y),(cx+12*u,shoulder_y),
               (cx+10*u,hip_y+6*u),(cx-10*u,hip_y+6*u)],fill=color,outline=outline)
    d.polygon([(cx+2*u,shoulder_y),(cx+12*u,shoulder_y),
               (cx+10*u,hip_y+6*u),(cx+2*u,hip_y+6*u)],fill=dark)
    # crossed collar (jiaoling) + inner garment
    d.polygon([(cx-6*u,shoulder_y),(cx+6*u,shoulder_y),(cx,shoulder_y+13*u)],fill=(240,232,214))
    d.line([cx-7*u,shoulder_y+1*u,cx+3*u,shoulder_y+15*u],fill=light,width=max(1,int(2.4*u)))
    d.line([cx+7*u,shoulder_y+1*u,cx-3*u,shoulder_y+15*u],fill=dark,width=max(1,int(2.4*u)))
    # robe folds
    for fx in (-7,-3,5):
        d.line([cx+fx*u,shoulder_y+16*u,cx+(fx*1.15)*u,hip_y+4*u],
               fill=dark,width=max(1,int(1.3*u)))
    # sash/belt
    d.rectangle([cx-10.5*u,hip_y-3*u,cx+10.5*u,hip_y+3*u],fill=(66,48,30))
    d.rectangle([cx-3*u,hip_y-3*u,cx+3*u,hip_y+3*u],fill=(214,170,72))
    d.line([cx+8*u,hip_y+3*u,cx+11*u+swing*2*u,hip_y+14*u],fill=(150,44,38),
           width=max(1,int(2.4*u)))
    if kind in ("officer","patrol"):
        # lamellar armour: small overlapping scales over chest only
        for r in range(3):
            for c in range(4):
                col=(168,174,184) if (r+c)%2==0 else (112,118,132)
                ax=cx+(-9+c*4.8)*u; ay=shoulder_y+(12+r*6)*u
                d.rectangle([ax,ay,ax+4.4*u,ay+5.4*u],
                            fill=col,outline=(70,74,86))
        # shoulder guards
        for side in (-1,1):
            d.polygon([(cx+side*9*u,shoulder_y-1*u),(cx+side*16*u,shoulder_y+5*u),
                       (cx+side*14*u,shoulder_y+13*u),(cx+side*9*u,shoulder_y+10*u)],
                      fill=(128,134,148),outline=(70,74,86))
    # arms: upper arm in wide sleeve + forearm + hand, opposite leg swing
    for side,ph,col in ((-1,-swing,color),(1,swing,dark)):
        shx=cx+side*11*u; shy=shoulder_y+4*u
        elx=cx+side*16*u+ph*5*u; ely=cy-6*u-bob
        hax=cx+side*15*u+ph*9*u; hay=cy+8*u-bob
        d.polygon([(shx,shy-3*u),(elx+side*5*u,ely-4*u),
                   (elx+side*3*u,ely+7*u),(shx-side*2*u,shy+9*u)],
                  fill=col,outline=outline)
        d.line([elx,ely,hax,hay],fill=skin_sh,width=max(2,int(4.6*u)))
        d.ellipse([hax-3*u,hay-3*u,hax+3*u,hay+4*u],fill=skin)
    # props
    if kind=="patrol":
        d.line([cx+19*u,cy-58*u,cx+16*u+swing*3*u,cy+52*u],fill=(110,78,44),
               width=max(2,int(3.2*u)))
        d.polygon([(cx+19*u,cy-70*u),(cx+15.5*u,cy-56*u),(cx+22.5*u,cy-56*u)],
                  fill=(216,222,232),outline=(130,138,152))
        d.polygon([(cx-24*u,cy-18*u-bob),(cx-13*u,cy-22*u-bob),
                   (cx-12*u,cy+16*u-bob),(cx-20*u,cy+22*u-bob),(cx-26*u,cy+8*u-bob)],
                  fill=(84,98,146),outline=(52,62,96))
        d.ellipse([cx-22*u,cy-8*u-bob,cx-15*u,cy+4*u-bob],fill=(196,164,76))
    if kind=="officer":
        # sheathed sword at waist, angled back
        d.line([cx+9*u,hip_y,cx+22*u+swing*3*u,hip_y+20*u],fill=(44,40,46),
               width=max(2,int(4.4*u)))
        d.line([cx+9*u,hip_y,cx+22*u+swing*3*u,hip_y+20*u],fill=(196,164,76),
               width=max(1,int(1.6*u)))
        d.line([cx+5*u,hip_y-4*u,cx+11*u,hip_y+2*u],fill=(92,64,36),
               width=max(2,int(3.4*u)))
    if kind=="merchant_male":
        d.rounded_rectangle([cx+13*u,cy-2*u-bob,cx+27*u,cy+10*u-bob],radius=1.2*u,
                            fill=(122,84,44),outline=(80,54,28))
        for i in range(3):
            d.ellipse([cx+(16+i*4.4)*u,cy+1*u-bob,cx+(19.4+i*4.4)*u,cy+5*u-bob],
                      fill=(238,200,92))
    if kind=="merchant_female":
        d.polygon([(cx+11*u,cy-4*u-bob),(cx+27*u,cy-4*u-bob),
                   (cx+23*u,cy+14*u-bob),(cx+15*u,cy+14*u-bob)],
                  fill=(158,122,72),outline=(104,78,42))
        d.ellipse([cx+12*u,cy-9*u-bob,cx+26*u,cy-1*u-bob],fill=(128,168,84))
    # neck + head (small, ~1/6 of height), ears, subtle face
    d.rectangle([cx-3*u,shoulder_y-7*u,cx+3*u,shoulder_y+2*u],fill=skin_sh)
    hx,hy=cx,cy-42*u-bob
    d.ellipse([hx-8.5*u,hy-10*u,hx+8.5*u,hy+10*u],fill=skin,outline=skin_sh)
    d.ellipse([hx-10.5*u,hy-2*u,hx-7*u,hy+4*u],fill=skin)
    d.ellipse([hx+7*u,hy-2*u,hx+10.5*u,hy+4*u],fill=skin)
    # eyes / brows / nose / mouth (tiny, not doll-like)
    for side in (-1,1):
        d.line([hx+side*2*u,hy-3.4*u,hx+side*5.4*u,hy-3.8*u],fill=hair,
               width=max(1,int(1.3*u)))
        d.ellipse([hx+side*3.7*u-1.1*u,hy-1.2*u,hx+side*3.7*u+1.1*u,hy+1.2*u],fill=hair)
    d.line([hx,hy+1*u,hx-1*u,hy+4.4*u],fill=skin_sh,width=max(1,int(1.2*u)))
    d.line([hx-2.4*u,hy+7*u,hx+2.4*u,hy+7*u],fill=(150,92,76),width=max(1,int(1.3*u)))
    if kind in ("officer","patrol"):
        col=(122,106,72) if kind=="officer" else (76,90,132)
        # helmet dome + neck guard + crest
        d.pieslice([hx-10*u,hy-15*u,hx+10*u,hy+5*u],180,360,fill=col,outline=tuple(int(v*.6) for v in col))
        d.polygon([(hx-11*u,hy-4*u),(hx+11*u,hy-4*u),(hx+13*u,hy+7*u),(hx-13*u,hy+7*u)],
                  fill=tuple(int(v*.78) for v in col))
        d.rectangle([hx-11*u,hy-6*u,hx+11*u,hy-3*u],fill=(58,54,58))
        if kind=="officer":
            d.polygon([(hx-2*u,hy-14*u),(hx+3*u,hy-14*u),
                       (hx+9*u+swing*3*u,hy-21*u),(hx+2*u,hy-19*u)],fill=(196,48,40))
    elif kind=="merchant_male":
        d.ellipse([hx-15*u,hy-11*u,hx+15*u,hy-4*u],fill=(176,142,84),
                  outline=(128,100,54))
        d.pieslice([hx-8*u,hy-16*u,hx+8*u,hy-2*u],180,360,fill=hair)
        d.polygon([(hx-5*u,hy+6*u),(hx+5*u,hy+6*u),(hx,hy+17*u)],fill=hair)
    elif female:
        d.pieslice([hx-9.5*u,hy-13*u,hx+9.5*u,hy+6*u],180,360,fill=hair)
        d.ellipse([hx-5*u,hy-17*u,hx+5*u,hy-9*u],fill=hair)  # bun
        d.line([hx+3*u,hy-14*u,hx+11*u,hy-17*u],fill=(222,176,80),
               width=max(1,int(1.8*u)))
        d.ellipse([hx+10*u,hy-18*u,hx+13*u,hy-15*u],fill=(196,80,96))
        for side in (-1,1):
            d.polygon([(hx+side*8*u,hy-6*u),(hx+side*11*u,hy-2*u),
                       (hx+side*10*u,hy+16*u),(hx+side*7*u,hy+10*u)],fill=hair)
    else:
        d.pieslice([hx-9*u,hy-13*u,hx+9*u,hy+5*u],180,360,fill=hair)
        d.ellipse([hx-4.4*u,hy-16.5*u,hx+4.4*u,hy-9*u],fill=hair)  # topknot
        d.line([hx-6*u,hy-13*u,hx+6*u,hy-13*u],fill=(90,70,50),width=max(1,int(1.6*u)))


def token(img, d, x, y, name, oid=None, officer=False, female=False,
          patrol=False, player=False, bubble=None, typ=""):
    cx, cy = xy(x, y)
    frame = (abs(int(x*3+y)) % 4)
    if patrol:
        draw_figure(d,cx,cy,"patrol",(77,97,158),0.225,frame); label=name
    elif officer or player:
        if player:
            d.ellipse([cx-15*S,cy+13*S,cx+15*S,cy+21*S],outline=(115,217,255),width=max(3,int(4*S)))
        draw_figure(d,cx,cy,"officer",(92,110,160) if not player else (70,140,90),0.24,frame)
        label=("★ " if player else "")+name
    else:
        kind=typ or ("merchant_female" if name.startswith("상인") and female else
                     "merchant_male" if name.startswith("상인") else
                     "citizen_female" if female else "citizen_male")
        color={"merchant_male":(184,115,41),"merchant_female":(46,140,128),
               "citizen_female":(199,107,133),"citizen_male":(82,112,158),
               "residence_woman":(204,122,148)}[kind]
        draw_figure(d,cx,cy,kind,color,0.20 if kind=="residence_woman" else 0.225,frame)
        if kind.startswith(("merchant","citizen")):
            merchant=kind.startswith("merchant"); br=int(8*S); bx,by=cx+11*S,cy-13*S
            d.ellipse([bx-br,by-br,bx+br,by+br],fill=(140,82,13) if merchant else (41,71,107),outline="white",width=max(1,int(2*S)))
            d.text((bx,by),"상" if merchant else "민",font=font(10,True),fill="white",anchor="mm")
        label=name
    lw = 42 if name.startswith(("상인", "시민")) else 32
    d.rounded_rectangle([cx-lw*S, cy+17*S, cx+lw*S, cy+35*S], radius=6, fill=(0, 0, 0, 150))
    d.text((cx, cy+26*S), label, font=font(12, officer), fill="white", anchor="mm")
    if bubble:
        # Portrait only inside the dialogue bubble (officers).
        has_portrait = (officer or player) and oid
        pw = 52*S if has_portrait else 0
        tw = max(120, len(bubble)*17) * S + pw
        bx0,bx1=cx-tw/2,cx+tw/2; by0,by1=cy-58*S,cy-20*S
        d.rounded_rectangle([bx0,by0,bx1,by1],radius=10,fill=(255,248,220),outline=(180,140,60),width=max(2,int(2*S)))
        d.polygon([(cx-8*S,by1),(cx+8*S,by1),(cx,by1+10*S)],fill=(255,248,220))
        if has_portrait:
            img.paste(portrait(oid,int(40*S)),(int(bx0+6*S),int(by0+1*S)))
            d=ImageDraw.Draw(img,"RGBA")
            d.rectangle([bx0+6*S,by0+1*S,bx0+46*S,by0+41*S],outline=(180,140,60),width=max(2,int(2*S)))
        d.text((cx+pw/2, cy-39*S), bubble, font=font(15, True), fill=(60,40,20), anchor="mm")

def render(c, filename):
    night = c.get("night", False)
    ground = {"capital": (96,110,74), "plain": (96,110,74),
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
    # Roads follow development: <35 dirt track (wheel ruts, gravel,
    # grass edges), 35-69 dirt with a stone band, >=70 paved stone
    # slabs with seams and curbs. Winter dusts any surface with snow.
    dev = c["development"]; stone = dev >= 70; mixed = not stone and dev >= 35
    alpha = 150 if night else 225
    road = (133,130,122,int(alpha*0.82)) if stone else (138,112,77,alpha) if mixed else (140,110,72,alpha)
    rw = 34 if stone else 30 if mixed else 25
    for y in (262, 55, -95, -218):
        rect(d, 0, y, 1140, rw, road)
    for x in (-545, -256, 256, 545):
        rect(d, x, 22, rw, 510, road)
    rect(d, 0, -80, 68 if stone else 58, 300, road)
    if not stone:
        rut = (92,69,41,140 if not night else 90)
        for y in (262, 55, -95, -218):
            for o in (-7, 7):
                rect(d, 0, y+o, 1120, 3, rut)
        for x in (-545, -256, 256, 545):
            for o in (-7, 7):
                rect(d, x+o, 22, 3, 490, rut)
        rr = random.Random(c["seed"] ^ 0x72ad)
        for _ in range(110):
            if rr.randint(0, 1):
                px, py = rr.randint(-560, 560), rr.choice((262,55,-95,-218)) + rr.randint(-9, 9)
            else:
                px, py = rr.choice((-545,-256,256,545)) + rr.randint(-9, 9), rr.randint(-228, 272)
            cxp, cyp = xy(px, py); grass = rr.randint(0, 3) == 0
            sz = (9 if grass else rr.randint(5, 9)) * S
            d.ellipse([cxp-sz/2, cyp-sz*0.35, cxp+sz/2, cyp+sz*0.35],
                      fill=(77,122,56,200) if grass else (107,87,56,180))
    if mixed or stone:
        band = rw if stone else 13
        if mixed:
            for y in (262, 55, -95, -218):
                rect(d, 0, y, 1140, band, (133,130,122,int(alpha*0.9)))
            for x in (-545, -256, 256, 545):
                rect(d, x, 22, band, 510, (133,130,122,int(alpha*0.9)))
        seam = (92,90,84,95); curb = (163,158,148,140)
        for y in (262, 55, -95, -218):
            for i in range(25):
                cxp, cyp = xy(-560+i*46, y)
                d.line([cxp, cyp-band/2*S, cxp, cyp+band/2*S], fill=seam, width=max(1, int(1.6*S)))
            if stone:
                for o in (-rw/2, rw/2):
                    rect(d, 0, y+o, 1140, 3, curb)
        for x in (-545, -256, 256, 545):
            for i in range(12):
                cxp, cyp = xy(x, -228+i*46)
                d.line([cxp-band/2*S, cyp, cxp+band/2*S, cyp], fill=seam, width=max(1, int(1.6*S)))
            if stone:
                for o in (-rw/2, rw/2):
                    rect(d, x+o, 22, 3, 510, curb)
    if season == "winter":
        for y in (262, 55, -95, -218):
            rect(d, 0, y, 1140, rw*0.8, (255,255,255,70))
        for x in (-545, -256, 256, 545):
            rect(d, x, 22, rw*0.8, 510, (255,255,255,70))

    # Dense background rooftops (ROTK8 city: grey tile roofs packed
    # between the named facilities), deterministic per city seed.
    bg_rng = random.Random(c["seed"]*7+3)
    density = 6 + c["development"]//6
    for _ in range(density):
        bx = bg_rng.randint(-540, 540); by = bg_rng.randint(-230, 250)
        if any(abs(bx-px)<105 and abs(by-py)<72 for px,py in SLOT_POS) or any(abs(by-ry)<34 for ry in (262,55,-95,-218)):
            continue
        bw = bg_rng.randint(52, 92); bh = bg_rng.randint(38, 60)
        hall(d, bx, by, bw, bh, season, night, False,
             roof_col=(92,96,104), wall=(226,214,190))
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
    ("merchant_female", 362, 55, "상인 이옥", "female_12", 0, None),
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
         subtitle="개간 90 · 상업 92 · 치안 88 · 훈련 85 · 민심 82 · 순찰 6명 · 걷는 장수·상인·시민(건물 비율) · 민가 소·중·대 · ★내 자택(직급 크기)",
         importance=5, capital=True, template="capital", water=True, seed=11, player_home=True, home_rank=4,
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
                + [c if c[3]!="상인 이옥" else
                   ("merchant_female",362,55,"상인 이옥","female_12",0,"도와주세요!")
                   for c in COMMON] + PATROLS6),
    dict(title="중도시 · 하내 — 발전도 55",
         subtitle="개간 55 · 상업 52 · 치안 55 · 훈련 50 · 민심 62 · 순찰 4명 · 걷는 장수·상인·시민(건물 비율) · 민가 소·중·대 · ★내 자택(직급 크기)",
         importance=3, capital=False, template="plain", water=True, seed=22, player_home=True, home_rank=6,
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
         subtitle="개간 25 · 상업 20 · 치안 30 · 훈련 35 · 민심 48 · 순찰 3명 · 걷는 장수·상인·시민(건물 비율) · 민가 소·중·대 · ★내 자택(직급 크기)",
         importance=2, capital=False, template="frontier", water=True,
         mountains=True, seed=33, player_home=True, home_rank=1, cultivation=25, commerce=20, security=30,
         training=35, development=22, morale=48, troops=1200,
         people=[("player", -330, 55, "마초", "ma_chao", 0, "약탈할까..?"),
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
    _scene["subtitle"] = _months + " · 순찰 4명 · 걷는 장수·상인·시민(건물 비율) · 민가 소·중·대 · ★내 자택(직급 크기)"
    SCENES.append(_scene)

if __name__ == "__main__":
    names = ["city-quarter-large.png", "city-quarter-medium.png",
             "city-quarter-small.png", "city-quarter-spy-day.png",
             "city-quarter-spring.png", "city-quarter-summer.png",
             "city-quarter-autumn.png", "city-quarter-winter.png"]
    for scene, name in zip(SCENES, names):
        render(scene, name)
