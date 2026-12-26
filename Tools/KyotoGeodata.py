"""Fetch only public geographic data. Local build steps later use the cache offline."""
from pathlib import Path
import sys, math, requests, json, time, hashlib
import numpy as np
from PIL import Image
from io import BytesIO
work=Path(sys.argv[1])
lat,lon=34.90667,135.72500
agent={'User-Agent':'Yodo-local-3D-survey/1.0 (offline rendering, data cache)'}
def fetch(path, url, **kw):
    f=work/path
    if f.is_file(): return f.read_bytes()
    r=requests.get(url,headers=agent,timeout=38,**kw)
    r.raise_for_status()
    if path.endswith('.json'): r.json()
    else: Image.open(BytesIO(r.content)).verify()
    f.write_bytes(r.content)
    print(path,len(r.content),hashlib.sha256(r.content).hexdigest()[:16],flush=True)
    return r.content
def dem():
    z=11
    tx=(lon+180)/360*2**z
    ty=(1-math.asinh(math.tan(math.radians(lat)))/math.pi)/2*2**z
    m=40075016.686*math.cos(math.radians(lat))/2**z/256
    ix,iy=round(tx)-1,round(ty)-1
    tiles=[]
    for y in [iy,iy+1]:
        row=[]
        for x in [ix,ix+1]:
            b=fetch(f'dem-{z}-{x}-{y}.png',f'https://cyberjapandata.gsi.go.jp/xyz/dem_png/{z}/{x}/{y}.png')
            rgb=np.asarray(Image.open(BytesIO(b)).convert('RGB'),dtype=np.int32)
            raw=rgb@np.array([65536,256,1])
            h=np.where(raw>2**23,raw-2**24,raw)*.01
            h[raw==2**23]=np.nan
            row.append(h)
        tiles.append(row)
    h=np.block(tiles);cx=(tx-ix)*256-.5;cy=(ty-iy)*256-.5
    print('DEM',cx,cy,m,np.nanmin(h),np.nanmax(h),h[round(cy),round(cx)])
    np.savez_compressed(work/'Yodo.npz',h=h.astype('f'),m=m,x=cx,y=cy)
def features():
    q='[out:json][timeout:30][bbox:34.8964,135.7113,34.9178,135.7385];(way[building];way[highway~"primary|secondary|tertiary|footway|residential|trunk|unclassified|raceway"];way[waterway];way[natural=water];way[railway=rail];way[railway=platform];way[leisure=track];way[leisure=stadium];way[sport=horse_racing];);out tags geom;'
    for server in ['overpass-api.de','overpass.kumi.systems']:
        try:
            data=fetch('yodo.json','https://'+server+'/api/interpreter',params={'data':q})
            ways=json.loads(data)['elements']
            print('ways:',len(ways),flush=True)
            for w in ways:
                t=w['tags']
                if t.get('leisure') in ['track','stadium'] or t.get('sport')=='horse_racing':
                    print('track',w['id'],t.get('name'),w.get('bounds'),len(w.get('geometry',[])))
            break
        except Exception as e: print('overpass unavailable',str(e)[:90],flush=True)
work.mkdir(exist_ok=True)
try:dem()
except Exception as e:print('dem unavailable',str(e)[:170])
features()
