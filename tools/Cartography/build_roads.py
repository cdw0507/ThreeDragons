"""Build estimated game roads. Run from repo root with Python 3.10+ and Pillow.
Terrain attribution and assumptions: docs/DATA_SOURCES.md.
"""
import concurrent.futures
import heapq
import json
import math
import tempfile
import time
import urllib.request
from pathlib import Path
from PIL import Image

cache = Path(tempfile.gettempdir()) / "td-elevation-z7"
cache.mkdir(exist_ok=True)
cities = {c["id"]: c for c in json.loads(Path("Assets/Data/cities.json").read_text(encoding="utf8"))["cities"]}
edges = {(a,e["to"]):e["crossing"] for a,c in cities.items() for e in c["connections"] if a<e["to"]}
N=16384

def point(c):
    lat=math.radians(c["latitude"])
    return round((c["longitude"]+180)*N/360),round(N*(1-math.asinh(math.tan(lat))/math.pi)/2)

def ll(x,y):
    return 360*x/N-180,math.degrees(math.atan(math.sinh(math.pi*(1-2*y/N))))

def bounds(a,b):
    x,y=point(cities[a])
    u,v=point(cities[b])
    return min(x,u)-20,max(x,u)+20,min(y,v)-20,max(y,v)+20

def fetch(key):
    x,y=key
    path=cache/f"{x}_{y}.png"
    if not path.exists():
        for i in range(4):
            try:
                url=f"https://s3.amazonaws.com/elevation-tiles-prod/terrarium/7/{x}/{y}.png"
                with urllib.request.urlopen(url,timeout=25) as response:
                    data=response.read()
                if not data.startswith(b"\x89PNG"): raise ValueError(url)
                path.write_bytes(data)
                break
            except Exception:
                if i==3: raise
                time.sleep(2)
    return key, Image.open(path).convert("RGB").resize((128,128),Image.Resampling.NEAREST)

keys=set()
for a,b in edges:
    l,r,t,d=bounds(a,b)
    keys.update((x,y) for x in range(l//128,r//128+1) for y in range(t//128,d//128+1))
print("Fetching",len(keys),flush=True)
with concurrent.futures.ThreadPoolExecutor(8) as pool:
    tiles=dict(pool.map(fetch,sorted(keys)))
print("Ready",flush=True)

from functools import lru_cache

river_file=cache/"rivers.json"
if not river_file.exists():
    urllib.request.urlretrieve("https://raw.githubusercontent.com/nvkelso/natural-earth-vector/master/geojson/ne_10m_rivers_lake_centerlines.geojson",river_file)
rivers={"yangtze":[], "yellow_river":[], "huai_river":[]}
for feature in json.loads(river_file.read_bytes())["features"]:
    name=feature["properties"]["name"]
    tag={"Yangtze":"yangtze","Chang Jiang":"yangtze","Huang":"yellow_river","Huai":"huai_river"}.get(name)
    if tag:
        for line in feature["geometry"]["coordinates"]:
            rivers[tag].extend(line)

@lru_cache(None)
def height(x,y):
    r,g,_=tiles[x//128,y//128].getpixel((x%128,y%128))
    return 256*r+g-32768

def search(a,b,tag):
    left,right,top,bottom=bounds(a,b)
    start,goal=point(cities[a]),point(cities[b])
    scale=40030/N*math.cos(math.radians(cities[a]["latitude"]))
    best={start:0}
    prev={}
    q=[(0,0,start)]
    while q:
        _,cost,at=heapq.heappop(q)
        if at==goal: break
        if best[at]<cost: continue
        x,y=at
        h=height(x,y)
        for dx,dy in ((0,1),(0,-1),(1,0),(-1,0),(1,1),(-1,1),(-1,-1),(1,-1)):
            nxt=(x+dx,y+dy)
            if not(left<=nxt[0]<=right and top<=nxt[1]<=bottom):continue
            z=height(*nxt)
            km=scale*math.hypot(dx,dy)
            grade=abs(h-z)/(1000*km)
            water=50 if z<0 and tag!="sea" else 0
            value=cost+km*(1+min(10,grade*6)+water+max(z,0)/6500)
            if best.get(nxt,1e20)<=value: continue
            prev[nxt]=at
            best[nxt]=value
            heapq.heappush(q,(value+scale*math.dist(nxt,goal),value,nxt))
    route=[goal]
    while route[-1]!=start: route.append(prev[route[-1]])
    return route[::-1]

def geo(c):
    return c["longitude"],c["latitude"]

def distance(a,b):
    lon,lat=map(math.radians,a)
    x,y=map(math.radians,b)
    return 12742*math.asin(math.sqrt(math.sin((lat-y)/2)**2+math.cos(lat)*math.cos(y)*math.sin((lon-x)/2)**2))

def road(a,b,tag):
    raw=search(a,b,tag)
    # Average nearby samples to avoid imposing grid-shaped turns.
    coords=[geo(cities[a])]
    for i in range(2,len(raw)-2,3):
        coords.append(ll(*(sum(v)/3 for v in zip(*raw[i-1:i+2]))))
    coords.append(geo(cities[b]))
    km=max(1,sum(map(distance,coords,coords[1:])))
    gain=sum(abs(height(*p)-height(*q)) for p,q in zip(raw,raw[1:]))
    slope=min(.14,gain/(km*1000))
    if tag=="mountain":slope=max(.10,slope)
    if tag=="sea":slope=0
    # Symmetric game cost; real slopes and day lengths vary in each direction.
    factor=round(math.exp(3.5*slope),3)
    cross=.5
    if tag in rivers:
        l,r,t,d=bounds(a,b)
        west,north=ll(l,t)
        east,south=ll(r,d)
        local=[p for p in rivers[tag] if west<p[0]<east and south<p[1]<north]
        if local:
            i=min(range(len(coords)),key=lambda i:min(math.dist(coords[i],p[:2]) for p in local))
            cross=max(.03,min(.97,sum(map(distance,coords[:i],coords[1:]))/km))
    return dict(a=a,b=b,km=round(km),factor=factor,tag=tag or "",cross=round(cross,4),
                xy=[round(n,5) for p in coords for n in p])

roads=[road(a,b,tag) for (a,b),tag in sorted(edges.items())]
assert len(roads)==294 and sum(len(r["xy"])//2-1 for r in roads)<15800
for r in roads:
    if r["a"] in ("jianan","luoyang","changan"): print({k:v for k,v in r.items() if k!="xy"})
Path("Assets/Resources/CampaignRoads.json").write_text('{"roads":[\n'+',\n'.join(json.dumps(r,separators=(',',':')) for r in roads)+'\n]}\n',encoding="utf8")
