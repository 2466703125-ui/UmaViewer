"""Local Hanshin fieldwork. Run with Python 3, numpy, scipy and shapely >=2.1.
Inputs are QA directory from HanshinGeodata and Views/Refinement from
-hanshin-refine-survey. Produce the local Blender survey and a measured profile table.
"""
import sys, csv, json, re
from pathlib import Path
from scipy.spatial import cKDTree
from scipy.ndimage import map_coordinates, distance_transform_edt
import numpy as np
import shapely as sh

qa,survey=map(Path,sys.argv[1:3])
def mesh(k):
 return np.loadtxt(survey/(k+'-triangles.csv'),delimiter=',',skiprows=1)[:,1:].reshape(-1,3,5)[:,:,:3]
def poly(k):
 p=np.vstack([mesh(k+'_lm0'+str(i)) for i in range(2)])
 a=sh.polygons(p[:,:,[0,2]].round(3))
 shape=sh.union_all(a[sh.area(a)>.000001],grid_size=.001).buffer(.022,join_style=2).buffer(-.022,join_style=2)
 return p,sorted(sh.get_parts(shape),key=lambda a:-a.area)

U,N=.95246,.30465
def path_profile():
    turf,t=poly('turf')
    dirt,d=poly('dirt')
    a,b=[np.array(i.coords) for i in sorted(t[0].interiors,key=lambda h:-h.length)]
    # Fit to measured junctions in this revision. Do not silently relabel spurs.
    def arc(v,start,end,via):
        def at(p):
            d=np.linalg.norm(v[:-1]-p,axis=1)
            assert d.min()<1.5, (p,d.min())
            return d.argmin()
        i,j,k=map(at,(start,end,via))
        order=1 if (k-i)%(len(v)-1)<(j-i)%(len(v)-1) else -1
        count=((j-i)*order)%(len(v)-1)
        return v[(i+np.arange(count+1)*order)%(len(v)-1)]
    outer=sh.Polygon(np.vstack([arc(a,(-78,-200),(-67,174),(289,-187)),
                                arc(b,(-132,193),(-152,-204),(-268,199))]))
    # Edge +5 m is a common independent proxy here, not JRA's distance convention.
    profiles={}
    with (qa/'Alignment.csv').open('w',newline='') as f:
        out=csv.writer(f); out.writerow(['line','s_proxy_m','x','height','z','curvature_radius_24m','surface_miss_m'])
        for k,shape,size,raw,surf in [('inner',sh.Polygon(a),1689,turf,t[0]),('outer',outer,2089,turf,t[0]),('dirt',sh.Polygon(d[0].interiors[0]),1517.6,dirt,d[0])]:
            assert shape.is_valid
            c=sh.LineString(shape.buffer(5,quad_segs=12).exterior.coords)
            s=np.arange(0,c.length,2.)
            o=c.project(sh.Point(291.23,68.26))
            def points(v):return sh.get_coordinates(sh.line_interpolate_point(c,(o+np.asarray(v))%c.length))
            if points([10])[0,0]<points([0])[0,0]:c=sh.reverse(c);o=c.length-o
            P=points(s)
            # Barycentric elevations on the measured turf/sand layer. Log
            # small gaps between original diverging sheets; never flatten them.
            tri=raw[:,:,[0,2]]
            ix=sh.STRtree(sh.polygons(tri))
            H=[];miss=[]
            for pt in P:
                i=int(ix.nearest(sh.Point(pt)))
                T=sh.Polygon(tri[i]);miss.append(T.distance(sh.Point(pt)))
                r,l,m=tri[i]; v=np.linalg.lstsq(np.vstack([l-r,m-r]).T,pt-r,rcond=None)[0]
                v=np.maximum(v,0);v/=max(1,v.sum())
                H.append(np.dot([1-v.sum(),*v],raw[i,:,1]))
            L=points(s-12)-P;R=points(s+12)-P
            def length(x):return np.linalg.norm(x,axis=1)
            radii=length(L)*length(R)*length(R-L)/np.maximum(.00001,2*abs(L[:,0]*R[:,1]-L[:,1]*R[:,0]))
            for i,(x,z) in enumerate(P):
                out.writerow([k,s[i],round(x,4),round(H[i],4),round(z,4),round(radii[i],1) if radii[i]<3000 else '',round(miss[i],3)])
            print(k,'edge,5m,length delta,range,95th nearest error,max,off-surface count',np.round([shape.length,c.length,c.length-size,np.ptp(H),np.percentile(miss,95),max(miss),sum(m>.05 for m in miss)],3))
            profiles[k]=np.c_[P[:,0],P[:,1],H].round(4).tolist()
    return profiles

# Local affine estimate from the stand long edge and the back stretch.
# x points west, z points south. For district context only.
ox,oz=130,26
def loc(p): return [-(p['lon']-135.36495)*91520-ox,-(p['lat']-34.78103)*110942-oz]
g=np.load(qa/'Hyogo.npz')
h=g['h'];h=h[tuple(distance_transform_edt(np.isnan(h),return_indices=True,return_distances=False))]
base,foot=poly('base')
outline=sh.Polygon(foot[0].exterior)
def sample(x,z):
    raw=map_coordinates(h,[g['y']+(z+oz)/g['m'],g['x']-(x+ox)/g['m']],order=1,mode='nearest')-19.9
    r=np.maximum(abs(x)/555,abs(z)/365)
    weight=np.clip((r-1)/.75,0,1)
    y=raw*weight-.8*(1-weight)
    # Keep original ground, paddock, tunnels and jump course in authority.
    # Taper terrain to the real apron instead of a rectangular moat. Keep
    # vertices under the stock mesh and the low seating wells below it.
    d=sh.distance(outline,sh.points(x,z))
    y-=np.clip((33-d)/16,0,1)*.92
    u,n=x*U-z*N,x*N+z*U
    y-=np.minimum(np.clip((n-174)/14,0,1),np.clip((257-n)/14,0,1))*np.clip(np.minimum(u+24,390-u)/18,0,1)*3.8
    return np.where((abs(z-378)<25)&(x>475)&(x<700),-.9,y)
gx=np.unique(np.r_[np.arange(-8400,-1600,100),np.arange(-1600,-720,40),np.arange(-720,721,12),np.arange(720,1601,40),np.arange(1600,8401,100),500,682])
gz=np.unique(np.r_[np.arange(-8400,-1600,100),np.arange(-1600,-720,40),np.arange(-720,721,12),np.arange(720,1601,40),np.arange(1600,8401,100),362,394])
X,Z=np.meshgrid(gx,gz);Y=sample(X,Z)
# Conservative depth bound per cell, not just spot checks. Keep every
# triangle of the far terrain below all intersecting parts of the playable
# original surfaces, including the approach to the uphill finish.
cells=sh.box(X[:-1,:-1],Z[:-1,:-1],X[1:,1:],Z[1:,1:])
tree=sh.STRtree(cells.ravel())
for rank in ('turf','dirt','base'):
    raw=base if rank=='base' else np.vstack([mesh(rank+'_lm00'),mesh(rank+'_lm01')])
    shapes=sh.polygons(raw[:,:,[0,2]])
    a,index=tree.query(shapes,predicate='intersects')
    row,col=np.unravel_index(index,cells.shape)
    threshold=raw[a,:,1].min(1)-.33
    before=np.max(Y[row,col]-threshold)
    for j in [0,1]:
        for k in [0,1]:
            np.minimum.at(Y,(row+j,col+k),threshold)
            assert np.all(Y[row+j,col+k]<=threshold+.0001)
    print(rank,'triangle / terrain pairs',len(a),'previous worst excess vs 33cm clearance',round(float(before),3))

def ground(p):
    x,z=p[:,0],p[:,1]
    def interp(a,v):
        j=np.searchsorted(a,v).clip(1,len(a)-1)
        return j,(v-a[j-1])/(a[j]-a[j-1])
    i,t=interp(gx,x);j,u=interp(gz,z)
    return (1-t)*((1-u)*Y[j-1,i-1]+u*Y[j,i-1])+t*((1-u)*Y[j-1,i]+u*Y[j,i])
profiles=path_profile()
# Only retain boundary station pairs to anchor a vertical retaining plinth.
ring=np.array(foot[0].exterior.simplify(.35).coords)
raw=base.reshape(-1,3)
height=raw[cKDTree(raw[:,[0,2]]).query(ring)[1],1]
rim=np.c_[ring,height].round(3)
data=json.loads((qa/'takarazuka.json').read_bytes())
buildings=[];roads=[]
blocked=sh.union_all([sh.Polygon(ring).buffer(5),sh.Polygon([(U*u+N*n,U*n-N*u) for u,n in [(-22,210),(390,210),(390,400),(-22,400)]]),sh.box(260,362,685,394),sh.box(190,240,325,394)])
sh.prepare(blocked)
for w in data['elements']:
    tags=w.get('tags',{});p=np.array([loc(pt) for pt in w.get('geometry',[]) if pt])
    if len(p)<2:continue
    center=p.mean(0);r=np.linalg.norm(center)
    if r>1750:continue
    if 'building' in tags:
        if len(p)<4 or not np.allclose(p[0],p[-1]): continue
        poly0=sh.Polygon(p)
        if not poly0.is_valid or sh.intersects(blocked,poly0) or poly0.area<max(24,(r-745)*.24):continue
        q=np.array(sh.orient_polygons(poly0.simplify(.45)).exterior.coords)[:-1]
        if len(q)<3:continue
        y=ground(q)
        floors=tags.get('building:levels','')
        ht=tags.get('height','').strip(' m')
        estimated=not ht.replace('.','',1).isdigit()
        tall=float(ht) if not estimated else (float(floors)*3 if floors.isdigit() else (5.6+w['id']%4*.69 if poly0.area<300 else 7.2+w['id']%7*1.35))
        buildings.append([q.round(2).tolist(),round(float(y.min())-1,2),round(float(y.mean())+np.clip(tall,2,90),2),w['id']%151,not estimated or floors.isdigit()])
    else:
        water=tags.get('waterway') in ('river','stream','canal','ditch')
        if not (water or 'railway' in tags or 'highway' in tags):continue
        if tags.get('tunnel','no') not in ('no','false'):continue
        width=({'river':51 if tags.get('name')=='武庫川' else (9 if tags.get('name')=='小仁川' else 21),'stream':4}.get(tags.get('waterway'),2) if water else (6 if 'railway' in tags else {'trunk':17,'primary':13,'secondary':10,'tertiary':8}.get(tags.get('highway'),4.8)))
        line=sh.LineString(p).difference(blocked)
        for piece in sh.get_parts(line):
            if piece.length<10 or piece.geom_type!='LineString':continue
            q=np.array(sh.segmentize(piece,5).coords);y=ground(q)+(.09 if water else .155)
            roads.append([np.c_[q,y].round(3).tolist(),width,2 if water else 1 if 'railway' in tags else 0])
print('district',len(buildings),'including tagged heights',sum(a[-1] for a in buildings),'paths',len(roads),'DEM grid',Y.shape,'z-range',Y.min(),Y.max(),'rim',len(rim))
(qa/'Field.json').write_text(json.dumps(dict(profiles=profiles,x=gx.tolist(),z=gz.tolist(),y=Y.round(3).tolist(),rim=rim.tolist(),buildings=buildings,roads=roads),separators=(',',':')))
