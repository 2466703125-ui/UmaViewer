"""Optional public-data cache. Do not overwrite an existing QA snapshot.
Usage: python -B Tools/ChukyoContextData.py .../Course-Test/Chukyo/Context
"""
from pathlib import Path
from io import BytesIO
import hashlib, json, math, sys
import numpy as np
import requests
from PIL import Image

work=Path(sys.argv[1])
lat,lon=35.06674,136.98944
agent={'User-Agent':'Chukyo-local-3D-survey/1.0 (offline rendering, data cache)'}
work.mkdir(exist_ok=True,parents=True)

def fetch(name,url,**kwargs):
    target=work/name
    if target.is_file():
        return target.read_bytes()
    r=requests.get(url,headers=agent,timeout=50,**kwargs)
    r.raise_for_status()
    if name.endswith('.json'):
        if len(r.json().get('elements',[]))<1000:
            raise ValueError('Insufficient features for context')
    else:
        Image.open(BytesIO(r.content)).verify()
    target.write_bytes(r.content)
    print(name,len(r.content),hashlib.sha256(r.content).hexdigest(),flush=True)
    return r.content

def terrain():
    z=11
    tx=(lon+180)/360*2**z
    ty=(1-math.asinh(math.tan(math.radians(lat)))/math.pi)/2*2**z
    m=40075016.686*math.cos(math.radians(lat))/2**z/256
    ix,iy=round(tx)-1,round(ty)-1
    assert (ix,iy)==(1802,810)
    tiles=[]
    for y in [iy,iy+1]:
        row=[]
        for x in [ix,ix+1]:
            png=fetch(f'dem-{z}-{x}-{y}.png',f'https://cyberjapandata.gsi.go.jp/xyz/dem_png/{z}/{x}/{y}.png')
            rgb=np.asarray(Image.open(BytesIO(png)).convert('RGB'),dtype=np.int32)
            raw=rgb@np.array([65536,256,1])
            h=np.where(raw>2**23,raw-2**24,raw)*.01
            h[raw==2**23]=np.nan
            row.append(h)
        tiles.append(row)
    h=np.block(tiles)
    cx=(tx-ix)*256-.5
    cy=(ty-iy)*256-.5
    print('DEM',cx,cy,m,np.nanmin(h),np.nanmax(h),h[round(cy),round(cx)])
    dest=work/'Chukyo.npz'
    if not dest.exists():
        np.savez_compressed(dest,h=h.astype('f'),m=m,x=cx,y=cy)
    else:
        with np.load(dest) as check:
            assert np.allclose(check['h'],h,equal_nan=True) and np.allclose([check['x'],check['y'],check['m']],[cx,cy,m])

terrain()
q='[out:json][timeout:32][bbox:35.055,136.974,35.078,137.005];(way[building];way[highway~"primary|secondary|tertiary|residential|trunk|unclassified|service"];way[natural=water];way[railway=rail];way[leisure=track];way[leisure=stadium];way[sport=horse_racing];);out tags geom;'
for server in ['overpass-api.de','overpass.kumi.systems','overpass.private.coffee']:
    try:
        ways=json.loads(fetch('Chukyo.json','https://'+server+'/api/interpreter',params={'data':q}))['elements']
        print(len(ways))
        for row in ways:
            t=row.get('tags',{})
            if t.get('leisure') in ['track','stadium'] or t.get('sport')=='horse_racing':
                print(row['id'],t.get('name'),row.get('bounds'))
        break
    except Exception as e:
        print(server,str(e)[:100],flush=True)
else:
    raise RuntimeError("No usable OSM snapshot")
