"""Tokyo Racecourse, 10006. Register the eight permanent jumps and infield.
Use python -B Tools/TokyoParkSurvey.py <QA root> after TokyoSurvey.cs.
Stored dimensions, centres and surface equations are metric. No original
geometry or textures are included in the exported Blender layer.
"""
from pathlib import Path
import csv
import json
import sys

import numpy as np
import shapely as sh
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components
from scipy.spatial import cKDTree


def read_mesh(path, name):
    rows=np.loadtxt(path/(name+'-triangles.csv'),delimiter=',',skiprows=1,ndmin=2)
    # Plan X,Z followed by depth Y and UV.
    return rows[:,1:].reshape(-1,3,5)[:,:,[0,2,1,3,4]]


def groups(triangles,accuracy=3):
    pts=triangles[:,:,:3].reshape(-1,3)
    unique,vid=np.unique(np.round(pts,accuracy),axis=0,return_inverse=True)
    vid=vid.reshape(-1,3)
    count=len(unique)
    mesh=coo_matrix((np.ones(vid.size),(vid.ravel(),vid[:,[1,2,0]].ravel())),
                    shape=(count,count))
    _,labels=connected_components(mesh,directed=False)
    ix=labels[vid[:,0]]
    order=ix.argsort()
    for sub in np.split(order,np.cumsum(np.bincount(ix))[:-1]):
        if len(sub):
            p=pts.reshape(-1,3,3)[sub].reshape(-1,3)
            lo,hi=p.min(0),p.max(0)
            yield sub,p,(lo+hi)*.5,hi-lo


class Surface:
    def __init__(self,triangles):
        plane=sh.polygons(triangles[:,:,:2])
        valid=sh.area(plane)>1.e-8
        self.v=triangles[valid]
        self.tree=sh.STRtree(plane[valid])

    def at(self,pt):
        hit=self.tree.query(sh.Point(pt),predicate='intersects')
        result=[]
        for k in hit:
            t=self.v[k]
            w=np.linalg.solve(np.vstack((t[:,:2].T,np.ones(3))),(*pt,1))
            if min(w)>-1.e-6:
                result.append(w@t[:,2:])
        return max(result, key=lambda y:y[0]) if result else None

    def elevation(self,pt):
        v=self.at(pt)
        return float(v[0]) if v is not None else None


def table(folder,filename,header,rows):
    with (folder/filename).open('w',encoding='utf8',newline='') as file:
        wr=csv.writer(file)
        wr.writerow(header.split(','))
        wr.writerows(rows)


# JRA regular fixture dimensions (height, total depth, brush depth).
SPECS=((1.20,4.,1.), (1.30,1.35,.70),(1.30,1.25,.60),(1.40,1.6,1.10),
       (1.30,1.25,.60),(1.40,1.70,1.20),(1.40,1.70,1.20),(1.40,1.70,1.20))


def jump_survey(raw, folder, course):
    approx=np.array([[182,142],[67,138],[-49,134],[-162,130],
                     [-49,-129],[55,-128],[172,-126],[385,12]])
    found={}
    removal=[]
    for name in ('base01','base02','base03','base04'):
        t=read_mesh(raw,name)
        allparts=list(groups(t,2))
        for sub,p,ctr,ext in allparts:
            if len(sub)!=76 or abs(ext[2]-.4)>.001:continue
            c=ctr[:2]
            errors=np.linalg.norm(approx-c,axis=1)
            if min(errors)>2:continue
            i=int(np.argmin(errors))+1
            assert i not in found
            _,_,basis=np.linalg.svd(p[:,:2]-c,full_matrices=False)
            along=basis[0,::-1]*(1.,-1.)
            if (along[0]>0)==(i<=4):along=-along
            across=along[::-1]*(-1.,1.)
            width=float(np.ptp(p[:,:2]@across))
            assert abs(width-17.985)<.003
            half=8.785
            # As surveyed, lateral wings at +/- 8.99 m stay outside the new
            # brush. Only the two low horizontal parts need replacement.
            upper=[s for s,v,a,b in allparts if len(s)==60 and np.linalg.norm(a[:2]-c)<.08]
            assert len(upper)==1
            triidx=np.sort(np.concatenate([sub,upper[0]]))
            for seq in np.split(triidx,np.flatnonzero(np.diff(triidx)>1)+1):
                removal.append((name,i,int(seq[0]),int(seq[-1])))
            H,D,pack=SPECS[i-1]
            sample=np.linspace(-.65,3.35,9) if i==1 else np.linspace(-D*.5,D*.5,7)
            ref=np.array([(s,v,1.)for s in sample for v in np.linspace(-half,half,41)])
            levels=[course.elevation(c+s*along+v*across) for s,v,_ in ref]
            mask=np.array([value is not None for value in levels])
            xy=ref[mask]
            y=np.asarray(levels)[mask].astype(float)
            du,dv,h=np.linalg.lstsq(xy,y,rcond=None)[0]
            residual=float(np.max(abs(y-xy@[du,dv,h])))
            print(i, name, 'samples',len(y),'of',len(levels),'height',round(h,4),
                  'max residual mm',round(residual*1000,2), 'axis',along)
            assert mask.mean()>.8 and residual<.046,(i,residual)
            found[i]=dict(id=i,frame=[*c.round(6),*along.round(9),round(h,6),
                                      round(du,8),round(dv,8)],
                          profile=[H,D,pack],half=half,groundErrorMm=round(residual*1e3,3),
                          samples=len(y))
    rows=[found[n] for n in range(1,9)]
    def encode(j):
        x,z,dx,dz,h,du,dv=j['frame']
        return [j['id'],x,h,z,dx,dz,*j['profile'][:2]]
    table(folder,'jumps.csv','id,x,y,z,dx,dz,height,depth',map(encode,rows))
    table(folder,'old-beams.csv','mesh,id,from,inclusiveEnd',sorted(removal))
    return rows


def sample_ground(land,p):
    p=np.atleast_2d(p)
    face=land.tree.nearest(sh.points(p))
    v=land.v[face]
    basis=(v[:,1:,:2]-v[:,:1,:2]).transpose((0,2,1))
    uv=np.linalg.solve(basis,(p-v[:,0,:2])[...,None])[...,0]
    weights=np.column_stack((1-uv.sum(axis=1),uv))
    y=(weights[:,:,None]*v[:,:,2:]).sum(axis=1)
    good=weights.min(axis=1)>-1.e-6
    return y,good


def position(frame,s,t=0.,h=0.):
    x,z,dx,dz,y,du,dv=frame
    return [x+s*dx-t*dz,y+du*s+dv*t+h,z+s*dz+t*dx]


def rail_curve(land, civil):
    from scipy.interpolate import CubicSpline
    knots=np.array([(-36,-50),(-36,-60),(-36,-70),(-35,-78),(-30,-81),(-20,-80),
                    (-10,-82),(2,-80),(14,-84),(30,-86),(45,-85),(52,-84),
                    (58,-80),(58,-73),(55,-70),(44,-66),(29,-60),(12,-52),
                    (-4,-45),(-18,-39),(-27,-37),(-33,-39),(-36,-50)])
    k=np.cumsum(np.r_[0,np.linalg.norm(np.diff(knots,axis=0),axis=1)])
    curve=CubicSpline(k,knots,bc_type='periodic')
    dense=curve(np.linspace(0,k[-1],1201))
    s=np.cumsum(np.r_[0,np.linalg.norm(np.diff(dense,axis=0),axis=1)])
    points=np.array([np.interp(np.linspace(0,s[-1],round(s[-1]/.78),endpoint=False),s,v)
                     for v in dense.T]).T
    mid=sh.points(points)
    query=sh.distance(mid,civil.geometries[civil.nearest(mid)])
    levels,ok=sample_ground(land,points)
    print('Rail',round(s[-1],2),'m. Minimum existing structure distance',round(min(query),3),
          points[query.argmin()], 'grade',levels[:,0].min(),levels[:,0].max(),'missing',sum(~ok))
    assert min(query)>1. and ok.all() and np.ptp(levels[:,0])<.0001
    return points.round(5).tolist()


def routes(folder,land,civil,jumps,course):
    # Stand-alone continuous walks, no respawning between corners.
    paths={
        'Market':[(101,83),(101,19),(138,19),(138,62),(135,71),(107,71),(107,25),(83,25),(83,67)],
        'Train':[(-46,-50),(-20,-50),(3,-61),(13,-71),(13,-78),(20,-80)],
        'Garden':[(-113,-56.5),(-151,-56.5),(-151,-83),(-178,-83),(-178,-69),(-155,-69)],
        'Barns':[(214,29),(214,-24),(208,-24),(208,7),(182,7),(182,-9.37),(208,-9.37)],
        'RoseWalk':[(-21,55.25),(-35,55.25)],
        'Hackberry':[(355,39),(351,45),(352,52),(350,55)]
    }
    route=[]
    for name,pts in paths.items():
        line=sh.LineString(pts)
        p=sh.get_coordinates(sh.line_interpolate_point(line,np.arange(0,line.length,.12)))
        elev,mask=sample_ground(land,p)
        mid=sh.points(p)
        distances=sh.distance(mid,civil.geometries[civil.nearest(mid)])
        i=distances.argmin()
        print(name, 'walk', round(line.length,1),'m, unsupported',sum(~mask),'min civil',round(distances[i],2),
              'at', p[i].round(2),'max grade',round(max(abs(np.diff(elev[:,0])))/.12,3))
        for x,z in pts:
            route.append([name,x,round(land.elevation((x,z)),6),z])
    table(folder,'routes.csv','run,x,y,z',route)
    shots=[]
    for j in jumps:
        fr=j['frame']
        i=j['id']
        dx,dz=fr[2:4]
        if i in (1,2,3,4,8):
            shots.append([f'ParkHurdle{i}',*position(fr,-6.8,-6.92,1.95),
                          *position(fr,.65 if i==1 else 0,-1.9,.86),51])
        if i==1:
            shots.append(['ParkWater',*position(fr,6.1,-8.51,1.77),
                          *position(fr,1.34,-2.61,.62),53])
            heading=np.degrees(np.arctan2(dx,dz))%360
            start=position(fr,-19)
            start[1]=course.elevation([start[0],start[2]])
    cam=[
        ('ParkRoses',-20.5,55.25,1.64,-28.,55.25,2.01,57),
        ('ParkRail',-30.,-54.,1.68,-36,-62,.74,52),
        ('ParkCrossing',-44,-49,1.67,-35,-50,1.36,54),
        ('ParkGarden',-143,-59,2.,-133,-69,.97,55),
        ('ParkGate',-155,-82,1.7,-166,-75,1.65,48),
        ('ParkMarket',99,70,1.78,86,48,1.52,60),
        ('ParkKitchen',87.,40.,1.63,76.,42.,1.22,49),
        ('ParkStable',214.,17.,1.72,198.,10.,2.46,53),
        ('ParkBarns',249.,34.,23.,213.,-4.,2.,49),
        ('ParkCanopy',365.,29.,3.4,346.5,47.,10.54,57),
        ('ParkVista',99.,-136.,114.,58.,9.,2.,53),
    ]
    for n,x,z,ey,u,v,ty,fov in cam:
        h=land.elevation((x,z))
        if h is None:h=course.elevation((x,z))
        h2=land.elevation((u,v))
        shots.append([n,x,round(h+ey,5),z,u,round(h2+ty,5),v,fov])
    table(folder,'shots.csv','name,ex,ey,ez,tx,ty,tz,fov',shots)
    spots=[('一号水沟','Water jump',*start,heading)]
    for zh,en,x,z,hdg in [('迷你铁路','Mini railway',-28,-56,228),
                          ('国际厩舍','Stables',214,20,239),('春日市集','Spring market',101,66,193)]:
        spots.append((zh,en,x,round(land.elevation((x,z)),6),z,hdg))
    table(folder,'spots.csv','zh,en,x,y,z,heading',spots)
    return paths


def ground_paint(raw,land,pts):
    from PIL import Image
    atlas=np.asarray(Image.open(raw/'atlas-tex_env_race10006_0000_112_base00.png').convert('RGB'))
    sample,ok=sample_ground(land,pts)
    u,w=((sample[:,1:]%1)*atlas.shape[0]).astype(int).T
    r,g,b=atlas[-1-w,u].astype(int).T
    green=(g>r+5)&(g>b+16)&(r>26)
    return sample[:,0], green&ok


def grove_survey(raw,folder,land,civil,race,paths):
    # The sign of X is reversed on the plan view from the main stand.
    # Intermittent groups around the western lawn, children's garden and
    # the backstretch. Preserve the oval, hedge gaps and sight corridors.
    clusters=[(-214,7,21,26,8),(-216,28,18,7,3),(-236,-20,10,11,3),
              (-259,37,14,26,4),(-275,-3,13,17,3),(-296,-36,24,22,6),
              (-246,-68,14,11,4),(-201,-69,11,14,3),(-216,64,24,6,3),
              (-177,75,14,6,2),(-99,-67,6,11,2),(17,-32,26,8,3),
              (35,-23,23,8,3),(107,-66,24,11,5),(139,-55,21,11,2),
              (147,-85,29,12,5),(208,-67,28,14,4),(266,-59,16,15,2),
              (300,-34,17,24,6),(319,0,15,20,4),(304,68,11,14,3),
              (240,74,14,10,3),(191,72,11,12,3),(42,71,7,7,1)]
    source=[r for r in csv.DictReader((raw/'mesh-inventory.csv').open(encoding='utf8'))
            if r['parent'].startswith('trees_pack')]
    xyz=np.asarray([[float(r['center'+axis]) for axis in 'xz'] for r in source])
    prior=cKDTree(xyz)
    screen=sh.union_all([sh.box(-137,74,-44,121),sh.box(99,79,169,129)])
    routes=sh.union_all([sh.LineString(p)for p in paths.values()])
    avoid=sh.union_all([screen, routes.buffer(4.),sh.box(-185,-90,-108,-48),
                        sh.box(-46,-91,71,-42),sh.box(154,-48,277,47),
                        sh.box(-60,-107,-43,-62),sh.box(-20,46,21,107)])
    rng=np.random.default_rng(1000607)
    shrubs=[]
    for n,(x,z,s,t,count) in enumerate(clusters):
        a=rng.uniform(0,2*np.pi,500)
        r=np.sqrt(rng.uniform(0,1,len(a)))
        pts=np.column_stack([x+s*r*np.cos(a),z+t*r*np.sin(a)])
        h,isgrass=ground_paint(raw,land,pts)
        ok=isgrass & (prior.query(pts)[0]>6.35) & (~sh.intersects(avoid,sh.points(pts)))
        pts,h=pts[ok],h[ok]
        if not len(pts):continue
        hp=sh.points(pts)
        ok=(sh.distance(hp,civil.geometries[civil.nearest(hp)])>4.45)
        ok&=sh.distance(hp,race.geometries[race.nearest(hp)])>8.
        found=0
        for p,height in zip(pts[ok],h[ok]):
            if any(np.linalg.norm(p-g[1:3])<7.31 for g in shrubs):continue
            levels,mask=sample_ground(land,p+np.array([[.65,0],[-.65,0],[0,.65],[0,-.65],
                                                        [1.65,0],[-1.65,0],[0,1.65],[0,-1.65]]))
            if not mask.all() or max(abs(levels[:,0]-height))>.105:continue
            if max(abs(levels[:4,0]-height))>.038:continue
            kind=int((found+n)%4==2)
            size=rng.uniform(7.4,10.8) if z<43 else rng.uniform(6.8,8.3)
            shrubs.append([n,*p.round(5),round(float(height),5),round(size,3),kind])
            found+=1
            if found==count:break
    hero=next(r for r in source if r['name']=='center_tree')
    x,z,breadth,height=[float(hero[k]) for k in ('centerx','centerz','sizex','sizey')]
    y=land.elevation([x,z])
    print('Groves',len(shrubs),'trees, landmark',x,z,y,'size',breadth,height)
    table(folder,'groves.csv','cluster,x,z,y,height,form',shrubs)
    return shrubs,[x,z,round(y,6),breadth,height]


def main(qa):
    raw=qa/'Survey'
    folder=qa/'Park'
    folder.mkdir(exist_ok=True)
    def joined(*names):return np.concatenate([read_mesh(raw,n)for n in names])
    turf=joined('turf_lm00','turf_lm01')
    track=Surface(turf)
    jumps=jump_survey(raw,folder,track)
    land=Surface(joined('base_lm00','base_lm01'))
    civil=sh.STRtree(sh.polygons(joined('base01','base02','base03','base04')[:,:,:2]))
    race=sh.STRtree(sh.polygons(np.concatenate([turf,joined('dirt_lm00','dirt_lm01')])[:,:,:2]))
    paths=routes(folder,land,civil,jumps,track)
    rail=rail_curve(land,civil)
    grove,hero=grove_survey(raw,folder,land,civil,race,paths)
    data=dict(jumps=jumps,rail=rail,grove=grove,hero=hero)
    (folder/'site.json').write_text(json.dumps(data,indent=1),encoding='utf8')


if __name__=='__main__':
    main(Path(sys.argv[1]))
