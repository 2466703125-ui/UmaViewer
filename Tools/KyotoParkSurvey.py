"""Register the surveyed Kyoto circuit. Run python -B Tools/KyotoParkSurvey.py <qa>.
Inputs are local survey csv files, output is a meter-based design in Park/.
"""
from pathlib import Path
import sys
import json
import numpy as np
import shapely as sh
from TokyoParkSurvey import read_mesh, groups, Surface, table, position, sample_ground


# JRA height, depth in direction of running, width of clipped brush.
SPECS=[(1.4,1.8,1.3),(1.2,3.7,.7),(1.4,2.4,1.5),(1.4,1.7,1.2),
       (1.2,1.85,1.2),(1.4,2.4,1.5),(1.4,2.4,1.4),(1.5,2.9,1.6),(.8,15.9,0.)]
CENTRES=np.array([[-234.54,91.12],[-128.10,75.16],[38.05,50.24],[-17.18,-122.15],
                  [-196.33,-125.75],[-305.12,-126.18],[-441.09,9.72],[-201.61,-107.98]])


def jump_survey(raw,folder,track,turf):
    remove=[]
    fixtures={}
    for name in ('base01','base02','base04'):
        for tri,points,c,size in groups(read_mesh(raw,name),2):
            distances=np.linalg.norm(CENTRES-c[:2],axis=1)
            if distances.min()>.1:continue
            i=int(distances.argmin())+1
            if not 20<=len(tri)<=54:continue
            fixtures.setdefault(i,[]).append((c,points))
            for seq in np.split(np.sort(tri),np.flatnonzero(np.diff(np.sort(tri))>1)+1):
                remove.append((name,i,int(seq[0]),int(seq[-1])))
    assert [len(fixtures[i]) for i in range(1,9)]==[2,2,2,2,2,2,1,2]
    road=sh.union_all(sh.polygons(turf[:,:,:2]),grid_size=.0001)
    verge=Surface(joined(raw,["base_lm00","base_lm01"]))
    jumps=[]
    for i,(height,depth,pack) in enumerate(SPECS,1):
        if i==9:
            # This section has no stock table. Recover the middle of the
            # inner branch at the station of #6 on the ordinary route.
            x6=jumps[5]['frame'][0]
            rows=[]
            for xx in np.linspace(x6-9,x6+9,19):
                section=sh.intersection(road,sh.LineString([(xx,-114),(xx,-88)]))
                rows.append([xx,section.centroid.y,section.length])
            x,z,w=np.array(rows).T
            slope=np.polyfit(x,z,1)[0]
            centre=np.array([x6,z.mean()])
            direction=np.array([-1,-slope])/np.hypot(1,slope)
            half=round((w.min()*.5-.413)*20)/20
        else:
            c,p=fixtures[i][0]
            centre=c[:2]
            # The minimum box gives a true surveyed normal where covariance
            # fitting would be distorted by the low-poly bevel on each end.
            box=sh.get_coordinates(sh.minimum_rotated_rectangle(sh.multipoints(p[:,:2])))
            edges=np.diff(box,axis=0)
            cross=edges[np.argmax(np.linalg.norm(edges,axis=1))]
            width=np.linalg.norm(cross)
            assert abs(width-(12.897 if i==8 else 17.198))<.005
            direction=cross[::-1]*np.array([1.,-1.])/width
            if (direction[1]<0 if i==7 else (direction[0]>0)!=(i<=3)):
                direction*=-1.
            half=6.273 if i==8 else 8.42
        side=direction[::-1]*np.array([-1.,1.])
        refs=np.array([(s,v,1.) for s in np.linspace(-.5 if i==2 else -.5*depth,
                              3.2 if i==2 else .5*depth,11) for v in np.linspace(-half,half,43)])
        xy=centre+refs[:,:2]@np.array([direction,side])
        h,ok=sample_ground(track,xy)
        # At #7 the final strip is on the turf verge. Its base mesh
        # has support a few millimetres below the running surface.
        if not ok.all():
            fallback,valid=sample_ground(verge,xy[~ok])
            assert valid.all(),(i,xy[~ok][~valid])
            h[~ok]=fallback
            ok[:]=True
        du,dv,base=np.linalg.lstsq(refs[ok],h[ok,0],rcond=None)[0]
        residual=max(abs(refs[ok]@[du,dv,base]-h[ok,0]))
        frame=[*centre.round(6),*direction.round(8),round(base,6),round(du,8),round(dv,8)]
        print('Jump',i,frame,'half',half,'samples',int(ok.sum()),'max mm',round(residual*1000,2))
        assert ok.all() and residual<.042,(i,residual)
        jumps.append(dict(id=i,profile=[height,depth,pack],frame=frame,half=half,
                          samples=int(ok.sum()),groundErrorMm=round(residual*1000,3)))
    def row(item):
        x,z,dx,dz,y,du,dv=item['frame']
        return item['id'],x,y,z,dx,dz,*item['profile'][:2],round(2*item['half'],3)
    table(folder,'jumps.csv','id,x,y,z,dx,dz,height,depth,width',map(row,jumps))
    bank=jumps[-1]['frame']
    table(folder,'banquette.csv','run,x,y,z',[
        ('Banquette',*position(bank,s,0,.8 if abs(s)<7.95 else 0)) for s in (-31,-14,-8.1,-7,0,7,8.1,16,24)])
    return jumps,remove


def joined(raw,names):
    return np.concatenate([read_mesh(raw,n) for n in names])


def shore_survey(raw,folder,terrain):
    """Find the actual inner lake void, including both island cut-outs.
    Rebuild only the obsolete two-sided rail cards, flat gate and bank faces.
    """
    replacements=[]
    fences=[]
    for name in ('base01','base02','base03','base04'):
        t=read_mesh(raw,name)
        for ix,verts,c,e in groups(t,3):
            if not (-430<c[0]<160 and -110<c[1]<102):continue
            tag=0
            if abs(e[2]-1.5)<.002 and abs(c[2]-.75)<.002:
                pp=np.round(t[ix,:,:2],4)
                edges=np.concatenate([pp[:,[a,b]] for a,b in ((0,1),(1,2),(2,0))])
                edges=edges[np.linalg.norm(edges[:,0]-edges[:,1],axis=1)>1]
                line=sh.line_merge(sh.union_all(sh.linestrings(edges)))
                assert line.geom_type=='LineString',c
                fences.append(line)
                tag=101
            if abs(e[2]-1.43837)<.002 and c[2]<-.5 and max(e[:2])>90:tag=100
            if name=='base02' and np.linalg.norm(c[:2]-[-119.515,-11.996])<.05:
                assert len(ix) in (116,4)
                tag=102
            if tag:
                for seq in np.split(np.sort(ix),np.flatnonzero(np.diff(np.sort(ix))>1)+1):
                    replacements.append((name,tag,int(seq[0]),int(seq[-1])))
    merged=list(sh.get_parts(sh.line_merge(sh.union_all(fences))))
    assert len(fences)==7 and len(merged)==3
    counts=[sum(b-a+1 for _,i,a,b in replacements if i==tag) for tag in (100,101,102)]
    assert counts==[206,532,120],counts
    earth=sh.union_all(sh.polygons(terrain[:,:,:2]),grid_size=.003)
    basin=sh.difference(sh.box(-396,-115,168,103),earth,grid_size=.003)
    pool=max(sh.get_parts(basin),key=sh.area)
    assert len(pool.interiors)==2 and abs(pool.area-58266)<2
    pool=sh.simplify(sh.orient_polygons(pool),.014)
    level=np.unique(joined(raw,['pond_01','pond_02'])[:,:,2])
    assert len(level)==1
    facets=sh.get_parts(sh.constrained_delaunay_triangles(pool))
    surf=sh.get_coordinates(sh.orient_polygons(facets)).reshape(-1,4,2)[:,:3]
    assert abs(sum(sh.area(facets))-pool.area)<.01
    shore=sh.get_coordinates(pool.exterior)
    # Avoid the two replacement vision structures and the original service
    # gate at x=-30. Rails stop just short of each enclosure.
    main=sh.Polygon([(-112.5,55.3),(-45.,44.7),(-45.77,39.18),(-113.3,49.9)])
    sub=sh.Polygon([(-281.7,76.5),(-256.3,72.5),(-257.1,67.21),(-282.52,71.2)])
    gates=sh.union_all([main,sub,sh.Polygon([(-44.51,41.),(-15.,36.6),(-15.6,32.4),(-45.2,36.8)])])
    fence=sh.difference(sh.union_all(merged),sh.buffer(gates,.18))
    rails=[sh.get_coordinates(l).tolist() for l in sh.get_parts(fence) if l.length>.38]
    meta=dict(level=float(level[0]),area=round(pool.area,3),perimeter=round(pool.exterior.length,3),
              stockRailLength=round(sum(l.length for l in fences),3),railLength=round(fence.length,3),
              shore=shore.tolist(),water=surf.tolist(),rails=rails)
    print('POND',meta['area'],'m^2, outer',meta['perimeter'],'m, rail',meta['railLength'],
          'm, sheets replaced',counts,flush=True)
    return meta,pool,fence,gates,replacements


front=[(-304,88.6),(-269,83.35),(-248,80.2),(-214,75.1),(-131,62.65),(-84,55.6),(-31,47.65),(11,41.35),(26,40.2),(31,39.4),(73,33.4),(96,28),(110,23),(120,17),(130,9),(139,-.55),(143.2,-7),(146,-13),(149,-31),(149,-59),(144,-75),(136,-86),(125,-95),(113,-101),(97,-106),(74,-108.7),(60,-109.65),(19,-109.65),(0,-109)]
back=[(-36,-109),(-89,-105.7),(-124,-102),(-148,-99.5),(-195,-97.1),(-247,-93.5),(-302,-89.3),(-356,-85.0),(-376,-82.5),(-392,-79),(-405,-71),(-415,-60),(-422,-47),(-426,-33),(-428,-16),(-428,0),(-427,17),(-424,31),(-419,45),(-412,56),(-401,67),(-388,76),(-373,83),(-352,88),(-332,90),(-316,90)]
loop=front+back+front[:1]


def park_routes(folder,land,jumps):
    routes={'InfieldLoop':loop,'Benten':[(-119.52,-17.8),(-119.52,-6.86)],
            'BankTop':[position(jumps[8]['frame'],s,0)[::2] for s in (-6,6)]}
    route=[]
    for name,pts in routes.items():
        line=sh.LineString(pts)
        xy=sh.get_coordinates(sh.segmentize(line,.15))
        ys=np.array([land.elevation(v) for v in xy]) if name!='BankTop' else np.ones(len(xy))
        assert None not in ys,(name,xy[ys==None])
        dy=np.abs(np.diff(ys))
        print(name,round(line.length,2),'m; largest vertical step (survey m)',round(float(max(dy)),4))
        assert max(dy)<.146,(name,xy[np.argmax(dy)])
        for x,z in pts:
            y=land.elevation((x,z)) if name!='BankTop' else position(jumps[8]['frame'],-6 if x==pts[0][0] else 6,0,.8)[1]
            route.append((name,x,round(y,6),z))
    table(folder,'routes.csv','run,x,y,z',route)
    shots=[]
    for item in jumps:
        i,fr=item['id'],item['frame']
        if i in (1,2,5,7,8):
            shots.append(('KyotoHurdle'+str(i),*position(fr,-6,-6.2,1.92),*position(fr,.16,-2.9,.8),54))
        if i==2:shots.append(('KyotoDitch',*position(fr,7.8,7.85,1.92),*position(fr,1.28,3.12,.55),51))
        if i==9:shots.append(('KyotoBank',*position(fr,-16.3,8.9,3.56),*position(fr,.4,.52,.56),56))
    shots.extend([
        ('BentenGate',-119.45,1.26,-18.99,-119.51,1.36,-12.,59),
        ('BentenPines',-92.,7.75,-32.,-123.,1.9,-11.,52),
        ('BentenLake',-232.,96.,-108.,-130.,.2,-3.,59),
        ('LakeEast',132.,2.23,-67.,69.,1.,-34.,47),
        ('LakeWest',-331.,2.4,-51.,-241.,1.,-9.,47),
        ('LakeFence',-164.,1.75,-87.1,-183.,.84,-77.23,54),
        ('LakeLoop',-162.,2.1,67.35,-92.,6.4,44.,55),
        ('LakeGrass',-305.,1.86,-74.,-277.,.55,-60.,53)])
    table(folder,'shots.csv','name,ex,ey,ez,tx,ty,tz,fov',shots)
    spots=[]
    for zh,en,i,lead in [('二号水濠','Water jump',2,25),('九号跳台','Bank approach',9,23)]:
        fr=jumps[i-1]['frame']
        pt=position(fr,-lead)
        spots.append((zh,en,*pt,round(np.degrees(np.arctan2(fr[2],fr[3]))%360,2)))
    for zh,en,x,z,hdg in [('内场主屏','Turf Vision',-125,61.75,103),('马场内池','Infield lake',-302,-65,38),
                          ('弁天岛','Benten islet',-119.52,-17.8,0),('西岸巡场路','Service circuit',-393,70,63)]:
        spots.append((zh,en,x,round(land.elevation((x,z)),6),z,hdg))
    table(folder,'spots.csv','zh,en,x,y,z,heading',spots)


def vegetation(land,lake,pool,fence,gates):
    """Choose low planting bands between the guard and retaining stones.
    Reject points in the original openings, fording ramps or screen service
    footprint. The west has room for a small number of low pines.
    """
    rng=np.random.default_rng(8119)
    herbs=[]
    rope=[]
    walk=sh.LineString(loop)
    points=np.array(lake['shore'])
    keepout=sh.union_all([gates,sh.Point(-302,-65).buffer(2.8),sh.Point(-393,70).buffer(2.3),
                          sh.Point(-246,70).buffer(5.2),sh.Point(-358,-34).buffer(8.8)])
    for a,b in zip(points,points[1:]):
        length=np.linalg.norm(b-a)
        v=(b-a)/length
        landward=v[::-1]*(1.,-1.)
        s=rng.uniform(.8,4.2)
        while s<length-.78:
            count=int(rng.integers(5,14))
            for i in range(count):
                if s>=length-.78:break
                root=a+s*v+landward*rng.uniform(.62,1.51)
                s+=rng.uniform(.4,.88)
                p=sh.Point(root)
                if min(sh.distance(p,pool),sh.distance(p,fence))<.59:continue
                if sh.distance(p,keepout)<1.18 or sh.distance(p,walk)<2.8:continue
                if sh.distance(p,fence)>10.2:continue
                y=land.elevation(root)
                if y is None or y<-.003 or y>.066:continue
                scale=rng.uniform(.28,.49)
                kind=0 if rng.random()<.51 else 1
                herbs.append([*root.round(4),round(y,5),round(scale,3),kind])
            s+=rng.uniform(4.2,15.6)
    # Low, irregular specimens well clear of the track, maintenance route,
    # judging structures and raised circular platform on the west bank.
    trees=[]
    for x,z,h,kind in [(-378,34,4.64,0),(-381,32,3.45,1),(-393,45,3.7,1),
                (-394,48,4.92,0),(-338,79,3.3,1),(-376,-19,3.62,1),
                (-363,-47,3.8,1),(-359,-49,4.18,0),(-340,-57,3.31,0),
                (-322,-64,3.93,1),(-271,-76,3.5,0),(-257,-77,3.2,1)]:
        p=sh.Point(x,z)
        if min(sh.distance(p,fence),sh.distance(p,pool))<2.2 or sh.distance(p,walk)<4.5:continue
        y=land.elevation((x,z))
        if y is not None:trees.append([x,z,round(y,5),h,kind])
    # Place real life rings on existing rail posts at sparse intervals.
    for k,strip in enumerate(lake['rails']):
        a=np.array(strip)
        for i in range(3,len(strip)-1,18):
            p=a[i]
            v=a[i+1]-p
            if np.linalg.norm(v)<.8:continue
            v/=np.linalg.norm(v)
            n=v[::-1]*[-1.,1.]
            if sh.distance(sh.Point(p+n),pool)<sh.distance(sh.Point(p),pool):v=-v
            if sh.distance(sh.Point(p),walk)>3.2 and sh.distance(sh.Point(p),gates)>6.:
                rope.append([*p,*v.round(7)])
    print('POND garden',len(herbs),'clumps',len(trees),'west trees',len(rope),'rings')
    return dict(herbs=herbs,trees=trees,rings=rope)


def patrol_road(land,turf):
    """Interpolate both edges of a low existing maintenance path.
    Leave the narrow horseway throats unchanged. Each quad is evaluated
    against the top support, not the first overlapping UV seam.
    """
    track=sh.union_all(sh.polygons(turf[:,:,:2]),grid_size=.001)
    rings=[]
    path=sh.LineString(loop)
    points=sh.get_coordinates(sh.segmentize(path,1.75))[:-1]
    for i,p in enumerate(points):
        vec=points[(i+1)%len(points)]-points[i-1]
        v=vec/np.linalg.norm(vec)
        n=v[::-1]*np.array([-1.,1.])
        width=min(1.67,float(sh.distance(sh.Point(p),track))-.59)
        if 18<p[0]<83 and p[1]>12:width=min(width,1.01)
        if 99<p[0]<148 and p[1]>-12:width=min(width,.97)
        assert width>.7
        ring=[]
        for x in (-1,-.82,-.568,0,.568,.82,1):
            q=p+n*width*x
            y=land.elevation(q)
            assert y is not None and y>-.001,(i,p,q,y)
            ring.append([*q.round(4),round(y+.0185+.0035*(1.-x*x),5)])
        rings.append(ring)
    # Sub-cm grade changes are preserved by the ribbon. Where the
    # original relief drops sharply, stop the path at the ground seam.
    r=np.array(rings)
    flags=np.ones(len(rings),dtype=bool)
    miss=[]
    for i,start in enumerate(r):
        end=r[(i+1)%len(r)]
        if max(abs(np.diff(start[:,2])))>.067 or max(abs(np.diff(end[:,2])))>.067:
            flags[i]=False
        for mid in ((start+end)*.5,):
            for a,b in zip(mid,mid[1:]):
                x,z,y=(a+b)*.5
                gap=y-land.elevation((x,z))
                if not .004<gap<.057:
                    flags[i]=False
                else:miss.append(gap)
    print('ROAD',sum(flags),'/',len(flags),'supported panels, centre offset mm',
          (np.quantile(miss,[0,.5,1])*1000).round(2))
    return dict(rings=rings,active=flags.tolist())


def main(qa):
    folder=qa/'Park'
    folder.mkdir(exist_ok=True)
    raw=qa/'Survey'
    turf=joined(raw,['turf_lm00','turf_lm01'])
    track=Surface(turf)
    jumps,remove=jump_survey(raw,folder,track,turf)
    terrain=joined(raw,['base_lm00','base_lm01'])
    land=Surface(terrain)
    lake,pool,fence,gates,extra=shore_survey(raw,folder,terrain)
    table(folder,'old-beams.csv','mesh,id,from,inclusiveEnd',sorted(remove+extra))
    park_routes(folder,land,jumps)
    garden=vegetation(land,lake,pool,fence,gates)
    road=patrol_road(land,turf)
    data=dict(jumps=jumps,lake=lake,garden=garden,road=road)
    (folder/'site.json').write_text(json.dumps(data,indent=1),encoding='utf8')


if __name__=='__main__':
    main(Path(sys.argv[1]))
