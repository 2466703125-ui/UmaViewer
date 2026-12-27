"""Build the Chukyo surroundings from cached public GSI and OSM measurements.
Usage: python -B Tools/ChukyoContext.py .../Course-Test/Chukyo
See CHUKYO-GEODATA.txt before distributing. No background network requests.
"""
from pathlib import Path
import sys, math, json, gzip, struct, csv, uuid
import numpy as np
from scipy.ndimage import map_coordinates
from scipy.spatial import cKDTree
import shapely as sh
from TokyoTrackSurvey import Surface

qa=Path(sys.argv[1])
cache=qa/'Context'
out=Path(__file__).resolve().parents[1]/'Assets/Resources/Chukyo/Context'
out.mkdir(parents=True,exist_ok=True)
ways=json.loads((cache/'Chukyo.json').read_text(encoding='utf8'))['elements']
dem=np.load(cache/'Chukyo.npz')
heights_gsi=np.nan_to_num(dem['h'],nan=0.)
coast=np.isnan(dem['h']).astype('f')
rng=np.random.default_rng(10007)
def coords(row):
    return np.array([[(p['lon']-136.98944)*91200,(p['lat']-35.06674)*110940]
                     for p in row.get('geometry',[]) if p])
theta = np.radians(35.1)
u = np.array([np.cos(theta),np.sin(theta)])
n = np.array([u[1],-u[0]])
c,s=np.cos(np.radians(5)),np.sin(np.radians(5))
rot=np.array([[c,s],[-s,c]])
tf=np.array([u,n]) @ rot
earth=np.array([-122.,-93.])
site=np.array([-222.2,119.85])@rot
def world(row):
    return (coords(row)-earth)@tf+site

def elevation(p):
    a=(p-site)@tf.T+earth
    ij=np.array([dem['y']-a[:,1]/dem['m'],dem['x']+a[:,0]/dem['m']])
    return map_coordinates(heights_gsi,ij,order=1,mode='nearest')-42.27

# Keep the authoring coordinates as (X,Z,H). Reverse winding on the way
# to Unity. HNG2 stores visible faces separately from the two physical sets.
groups=[]
def batch(label, p, color, kind, flag, lod=0, upwards=False):
    if len(p)==0:return
    p=np.asarray(p,dtype='f').reshape(-1,3,3)
    color=np.broadcast_to(np.asarray(color,dtype='u4'),(len(p),))
    kind=np.broadcast_to(np.asarray(kind,dtype='u1'),(len(p),))
    flag=np.broadcast_to(np.asarray(flag,dtype='u1'),(len(p),))
    normals=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0])
    lengths=np.linalg.norm(normals,axis=1)
    keep=lengths>1.e-6
    normals=normals[keep]/lengths[keep,None]
    color=color[keep];kind=kind[keep];flag=flag[keep];p=p[keep]
    if upwards:
        down=normals[:,2]<0
        p[down]=p[down,::-1]
        normals[down]*=-1
    rgba=np.column_stack([color>>16,color>>8,color,kind]).astype('u1')
    for k in range(0,len(p),65000):
        sl=slice(k,k+65000)
        groups.append((label+' '+str(k//65000),lod,p[sl],normals[sl],rgba[sl],flag[sl]))

def write():
    stats=[]
    with gzip.GzipFile(str(out/'Toyoake.bytes'),'wb',compresslevel=3,mtime=0) as f:
        f.write(struct.pack('<4si',b'HNG2',len(groups)))
        for label,lod,p,normal,rgba,flags in groups:
            name=('09 Context | '+label).encode('utf8')
            n=len(p)*3
            buf=np.empty((len(p),3,28),dtype='u1')
            v=np.ascontiguousarray(p[:,::-1,:][:,:,[0,2,1]],dtype='<f4')
            buf[:,:,:12]=v.view('u1')
            buf[:,:,12:24]=np.ascontiguousarray(normal[:,[0,2,1]]).view('u1')[:,None,:]
            buf[:,:,24:]=rgba[:,None,:]
            assert np.isfinite(v).all()
            f.write(struct.pack('<5i',len(name),lod,n,n,n));f.write(name)
            f.write(buf.tobytes());f.write(np.arange(n,dtype='<i4').tobytes())
            for target in [1,2]:
                a=v[flags==target].reshape(-1,3)
                unique,ids=np.unique(a,axis=0,return_inverse=True)
                f.write(struct.pack('<ii',len(unique),ids.size))
                f.write(unique.tobytes());f.write(ids.astype('<i4').tobytes())
            stats.append((label,lod,len(p),sum(flags==1),sum(flags==2)))
    with (cache/'sections.csv').open('w',encoding='utf8',newline='') as f:
        w=csv.writer(f);w.writerow(['name','lod','faces','floors','solids']);w.writerows(stats)
    for path,copy in [(out,'SapporoStudy'),(out/'Toyoake.bytes','TokyoTrackPlan.bytes')]:
        file=Path(str(path)+'.meta')
        if not file.exists():
            import re
            text=(out.parents[1]/(copy+'.meta')).read_text(encoding='utf-8-sig')
            file.write_text(re.sub('guid: [0-9a-f]+','guid: '+uuid.uuid4().hex,text,count=1), encoding='utf8')
    print('sections',len(stats),'total triangles',sum(g[2] for g in stats))

def triangles(poly):
    pieces=sh.get_parts(sh.constrained_delaunay_triangles(poly))
    return sh.get_coordinates(pieces).reshape(-1,4,2)[:,:3]

def aligned(x1,z1,x2,z2):
    return sh.Polygon(np.array([[x1,z1],[x2,z1],[x2,z2],[x1,z2]])@rot)

# The constrained boundary is the union of the native surface and the new
# concourse, not a horizontal sheet through the course's underground routes.
base=Surface(qa/'Survey','base')
native=sh.Polygon(base.islands[0].exterior)
inside=native.union(aligned(-210,73.45,-5,186)).union(aligned(-289,87,-210,105))
closed=sh.Polygon(inside.exterior)
axis=sh.get_coordinates(closed.exterior)
heights,gap=base.heights(axis)
heights=np.where(gap<.002,heights,.145)
tree=cKDTree(axis)
def transition(p):
    d,i=tree.query(p)
    w=np.clip((d-14)/210,0,1)
    return heights[i]+(elevation(p)-heights[i])*w*w*(3-2*w)

def lifted(xy,h):
    return np.dstack([xy,h.reshape(-1,3)])

def terrain():
    # The plaza seam honours every measured vertex. Subsequent squares are
    # sampled densely in the city and more sparsely across the distant hills.
    tile=sh.segmentize(sh.box(-432,-360,576,216),24.)
    p=triangles(tile.difference(closed))
    h=transition(p.reshape(-1,2))
    near=lifted(p,h)
    sums=[near]
    prev=tile
    for half,spacing in [(1728,24),(4032,72),(9504,144)]:
        q=np.arange(-half,half+1,spacing)
        x,z=np.meshgrid(q,q)
        points=np.column_stack([x.ravel(),z.ravel()])
        # Add all edge vertices of the preceding grid. This ensures every
        # ring meets its neighbour even when the resolution changes.
        a=points[~sh.intersects_xy(prev,points[:,0],points[:,1])]
        a=np.unique(np.vstack([a,sh.get_coordinates(prev.exterior)]),axis=0)
        from scipy.spatial import Delaunay
        ids=Delaunay(a).simplices
        mid=a[ids].mean(1)
        ids=ids[~sh.contains_xy(prev,mid[:,0],mid[:,1])]
        tile=sh.segmentize(sh.box(-half,-half,half,half),spacing)
        assert abs(sh.area(sh.polygons(a[ids])).sum()+prev.area-tile.area)<1.
        sums.append(np.column_stack([a,transition(a)])[ids])
        prev=tile
    near=np.concatenate(sums[:2])
    for i,p in enumerate([near,*sums[2:]]):
        x,z,h=p.mean(1).T
        d=np.hypot(x,z)
        tint=np.where(d<1560,0xa4a395,np.where(h>3,0x566f50,np.where(h< -20,0x78866e,0x677e58)))
        tint=np.where((d<645)&(z<130),0x658353,tint)
        if i==2:
            a=(np.column_stack((x,z))-site)@tf.T+earth
            ij=np.array([dem['y']-a[:,1]/dem['m'],dem['x']+a[:,0]/dem['m']])
            sea=map_coordinates(coast,ij,order=1,mode='nearest')>.5
            tint=np.where(sea,0x7392a2,tint)
        else:sea=np.zeros(len(p),bool)
        batch('Owari elevation '+str(i),p,tint,np.where(sea,0,31),1,upwards=True)
    return near

ground=terrain()
bound=closed.buffer(12)
sh.prepare(bound)
print('base',len(ground),flush=True)

floor_polys=sh.polygons(ground[:,:,:2])
floor_index=sh.STRtree(floor_polys)
def samples(xy):
    ids=floor_index.nearest(sh.points(xy))
    q=ground[ids]
    uv=np.linalg.solve((q[:,1:,:2]-q[:,:1,:2]).transpose(0,2,1),(xy-q[:,0,:2])[:,:,None])[:,:,0]
    return (uv*(q[:,1:,2]-q[:,:1,2])).sum(1)+q[:,0,2]

def solids():
    houses=[]
    for row in ways:
        t=row['tags']
        if 'building' not in t or t['building']=='roof':
            continue
        p=world(row)
        if len(p)<4 or abs(p).max()>1512 or np.linalg.norm(p.mean(0))>1410:
            continue
        shape=sh.Polygon(p)
        if not shape.is_valid or shape.area<12 or bound.intersects(shape):
            continue
        if shape.area<35 and np.linalg.norm(p.mean(0))>920:
            continue
        shape=shape.simplify(.32)
        height=float(t.get('height') or (float(t.get('building:levels',2))*3.18+rng.uniform(-.3,1.4)))
        houses.append((row['id'],sh.orient_polygons(shape),np.clip(height,2.3,72),int('height' in t)))
    print('buildings',len(houses),'tagged',sum(row[3] for row in houses),flush=True)
    # Spatial sectors keep off-axis lots out of the draw list.
    centers=sh.get_coordinates(sh.centroid([row[1] for row in houses]))
    ids=np.floor(centers/490).astype(int)
    keys=ids[:,0]*20+ids[:,1]
    tones=[0xccc4b5,0xcccbc8,0xbdb2a4,0xafa399,0xd8d4c9,0xc1b1a4,0xb8aaa1,0x998f82]
    tiles=[0x56616c,0x697887,0x6c7073,0x515961,0x7e7070,0x8f8079,0x8b8277]
    for key in sorted(set(keys)):
        idx=np.flatnonzero(keys==key)
        polys=np.array([houses[i][1] for i in idx])
        heights=np.array([houses[i][2] for i in idx])
        xy,owner=sh.get_coordinates(polys,return_index=True)
        y=samples(xy)
        base=np.full(len(idx),1e5)
        top=np.full(len(idx),-1e5)
        np.minimum.at(base,owner,y)
        np.maximum.at(top,owner,y)
        top+=heights
        # Storeys, mullions and warm night windows are supplied by material 30.
        walls=rng.choice(tones,len(idx))
        roofs=rng.choice(tiles,len(idx))
        ids=np.flatnonzero(owner[:-1]==owner[1:])
        pairs=np.column_stack((ids,ids+1))
        low=np.column_stack((xy,base[owner]-.20))
        high=np.column_stack((xy,top[owner]))
        faces=np.concatenate([low[pairs],high[pairs[:,::-1]]],axis=1)
        wall=faces[:,[[0,1,2],[0,2,3]]].reshape(-1,3,3)
        parts,home=sh.get_parts(sh.constrained_delaunay_triangles(polys),return_index=True)
        planar=sh.get_coordinates(parts).reshape(-1,4,2)[:,:3]
        roof=lifted(planar,np.repeat(top[home],3))
        down=sh.is_ccw(sh.linearrings(planar))==False
        roof[down]=roof[down,::-1]
        batch('Houses '+str(key),np.concatenate((wall,roof)),
              np.r_[np.repeat(walls[owner[ids]],2), roofs[home]],
              np.r_[np.full(len(wall),30), np.full(len(roof),3)],2)
    return sh.STRtree(np.array([row[1] for row in houses]))

houses=solids()
# Drape each road on the actual terrain triangles. Cut the pavement into
# small pieces along terrain edges, with identical slopes and no collision lips.
def ribbons():
    kinds={'trunk':10.6,'secondary':7.8,'tertiary':6.4,'unclassified':4.2,'residential':4.2,'service':3.5,'rail':3.1}
    regions={}
    data=[]
    for w in ways:
        t=w['tags'];tag=t.get('highway') or t.get('railway') or t.get('natural')
        p=world(w)
        if len(p)<2 or min(np.linalg.norm(p,axis=1))>1500: continue
        if tag=='water' and len(p)>=4:
            poly=sh.Polygon(p)
            if poly.is_valid:regions.setdefault('pond',[]).append(poly)
            continue
        if tag not in kinds: continue
        lane=sh.LineString(p)
        if lane.length<.05:continue
        group='rail' if tag=='rail' else 'main' if kinds[tag]>6. else 'road'
        geom=lane.buffer(kinds[tag]*.5,quad_segs=1,cap_style='flat',join_style='bevel')
        regions.setdefault(group,[]).append(geom)
        data.append(geom)
        if group=='rail':
            for offset in (-.54,.54):
                rail=lane.offset_curve(offset).buffer(.08,quad_segs=1)
                regions.setdefault('steel',[]).append(rail)
        elif group=='main':
            regions.setdefault('paint',[]).append(lane.buffer(.075,quad_segs=1))
    for name,color,kind,rise in [('pond',0x487277,0,.012),('road',0x787975,7,.021),
            ('main',0x616363,7,.034),('paint',0xd5c99a,0,.048),
            ('rail',0x706460,7,.041),('steel',0x9fa4ab,3,.062)]:
        if not regions.get(name): continue
        polygons=np.array(regions[name])
        # Clip to a kilometre-scale local tile and keep clear of the campus.
        core=closed.buffer(2.)
        polygons=sh.intersection(polygons,sh.box(-1510,-1510,1510,1510))
        mask=sh.intersects(polygons,core)
        polygons[mask]=sh.difference(polygons[mask],core)
        a,b=floor_index.query(polygons,predicate='intersects')
        steps=sh.intersection(polygons[a],floor_polys[b])
        parts,ind=sh.get_parts(sh.constrained_delaunay_triangles(steps),return_index=True)
        portals=sh.get_coordinates(parts).reshape(-1,4,2)[:,:3]
        q=ground[b[ind]]
        uv=np.linalg.solve((q[:,1:,:2]-q[:,:1,:2]).transpose(0,2,1),(portals-q[:,:1,:2]).transpose(0,2,1))
        heights=np.einsum('nij,ni->nj',uv,q[:,1:,2]-q[:,:1,2])+q[:,:1,2]+rise
        batch('Meitetsu '+name,lifted(portals,heights),color,kind,0,
              1200 if name in ('paint','steel') else 0,upwards=True)
    return sh.STRtree(data)

roads=ribbons()
print('streets done',flush=True)

# Low tree groups in residual lots and along the outer perimeter. Avoid
# private buildings, roadways and the separate courtyard planting pass.
def plantings():
    area=rng.uniform([-910,-850],[1020,760],size=(2250,2))
    p=sh.points(area)
    keep=~sh.contains_xy(closed.buffer(21),area[:,0],area[:,1])
    for index in [houses,roads]:
        blocked,_=index.query(p,predicate='dwithin',distance=4.8)
        keep[blocked]=False
    for w in ways:
        if w['tags'].get('natural')=='water':
            shape=sh.Polygon(world(w))
            keep &= ~sh.contains_xy(shape.buffer(4),area[:,0],area[:,1])
    lots=area[keep]
    heights=samples(lots)
    trunks=[];leaves=[];paints=[]
    lobes=[];tints=[]
    canopy=np.random.default_rng(7100732)
    for (x,z),h0 in zip(lots,heights):
        h=rng.uniform(6.,12.)
        angle=rng.uniform(0,6.28)+np.arange(6)*np.pi/3
        dirs=np.column_stack([np.cos(angle),np.sin(angle),np.zeros(6)])
        def ring(y,r):return dirs*r+[x,z,h0+y]
        def span(a,b):
            grid=np.stack([a,np.roll(a,-1,axis=0),np.roll(b,-1,axis=0),b],axis=1)
            return grid[:,[[0,1,2],[0,2,3]]].reshape(-1,3,3)
        trunk=span(ring(-.34,h*.024),ring(h*.56,h*.013))
        trunks.append(trunk)
        base=max(2.85,.34*h)
        low=ring(base,h*.13)
        mid=ring(.60*h,h*.34*rng.uniform(.8,1.2))
        high=ring(.88*h,h*.22)
        crown=np.concatenate([span(low,mid),span(mid,high),span(high,ring(h,0)),span(ring(base,0),low)])
        leaves.append(crown)
        colour=rng.choice([0x647d4b,0x4c7543,0x365f44,0x6a8050,0x547345])
        paints.extend([colour]*len(crown))
        # Keep the original trunks and walk clearances. A separate sequence
        # avoids moving trees when adding the low-detail side branches.
        phase=angle[0]
        for j in range(5):
            a=phase+2.39996*j
            off=canopy.uniform(.156,.204) if j<4 else .079
            center=np.array([x+h*off*np.cos(a),z+h*off*np.sin(a),h0+h*(.546+j*.073)])
            w=h*canopy.uniform(.151,.205)
            r=h*canopy.uniform(.142,.181)
            branch=dirs*canopy.uniform(.77,1.2,(6,1))*w+center
            branch[:,2]+=canopy.uniform(-.33,.33,6)*r
            bottom=np.tile(center-[0,0,r],(6,1))
            bottom[:,2]=np.maximum(bottom[:,2],h0+base)
            tip=np.tile(center+[0,0,r],(6,1))
            collar=(branch*2+tip)/3
            collar[:,:2]=center[:2]+(collar[:,:2]-center[:2])*1.127
            lobe=np.concatenate([span(bottom,branch),span(branch,collar),span(collar,tip)])
            lobes.append(lobe)
            light=canopy.uniform(.89,1.025)+j*.029
            rgb=np.rint(np.array([colour>>16,(colour>>8)&255,colour&255])*light).astype(int)
            tints.extend([int(rgb@[65536,256,1])]*len(lobe))
    print('Schematic trees',len(lots),flush=True)
    batch('Toyoake trunks',np.concatenate(trunks),0x635343,0,2)
    batch('Toyoake trees',np.concatenate(leaves),paints,32,2)
    batch('Toyoake foliage',np.concatenate(lobes),tints,32,0)

plantings()
write()
