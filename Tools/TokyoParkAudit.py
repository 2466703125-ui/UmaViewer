"""Re-read the isolated Park HNG2 stream to check collision provenance.
Use python -B Tools/TokyoParkAudit.py <QA root> after TokyoParkCheck.py.
No Unity instance or project mutation is involved.
"""
from pathlib import Path
import json
import sys
import numpy as np
import shapely as sh

from TokyoParkSurvey import table,read_mesh,Surface,sample_ground

import gzip,struct
def hng(path):
    with gzip.open(path) as f:
        def ints(n):return struct.unpack('<'+'i'*n,f.read(n*4))
        assert f.read(4)==b'HNG2'
        for _ in range(ints(1)[0]):
            nm,lod,n,ni,raw=ints(5)
            name=f.read(nm).decode()
            v=np.frombuffer(f.read(28*n),'u1').reshape(-1,28)
            idx=np.frombuffer(f.read(ni*4),'<i4').reshape(-1,3)
            pos=v[:,:12].copy().view('<f4')[:,[0,2,1]]
            faces=pos[idx]
            color=v[idx[:,0],24:]
            groups=[]
            for i in range(2):
                nv,j=ints(2)
                w=np.frombuffer(f.read(nv*12),'<f4').reshape(-1,3)[:,[0,2,1]]
                ix=np.frombuffer(f.read(j*4),'<i4').reshape(-1,3)
                groups.append(w[ix])
            yield name,lod,faces,color,groups[0],groups[1]
        assert not f.read(1)


import csv
def path_checks(folder,colliders):
    geom=np.concatenate([g for _,g in colliders],axis=0)
    labels=np.repeat([lab for lab,g in colliders], [len(g) for lab,g in colliders])
    # Each route has a narrow Y range. Include every solid intersecting
    # the conservative walking height band of the whole polyline.
    shapes=sh.polygons(geom[:,:,:2])
    route={}
    for row in csv.DictReader((folder/'routes.csv').open(encoding='utf8')):
        route.setdefault(row['run'],[]).append([float(row[c]) for c in ('x','z','y')])
    results=[]
    for run,xyz in route.items():
        p=np.array(xyz)
        line=sh.LineString(p[:,:2])
        use=(geom[:,:,2].max(axis=1)>p[:,2].min()+.18)&(geom[:,:,2].min(axis=1)<p[:,2].max()+2.1)
        i=np.flatnonzero(use)[np.argmin(sh.distance(shapes[use],line))]
        d=float(sh.distance(shapes[i],line))
        print(run,round(d,3),labels[i],geom[i].mean(axis=0))
        results.append((run,len(xyz),round(line.length,4),round(d,4),str(labels[i])))
    return results


def triset(group):
    return set(map(tuple,group.reshape(-1,9).tolist()))


def profile(jump,solid):
    x,z,dx,dz,h,du,dv=jump['frame']
    height,depth,pack=jump['profile']
    offset=solid[:,:,:2].astype(np.float64)-[x,z]
    s=offset@[dx,dz]
    t=offset@[-dz,dx]
    y=solid[:,:,2]-h-du*s-dv*t
    # At the course centre the side marker boards must not inflate the profile.
    crosses=(t.min(axis=1)<-1.)&(t.max(axis=1)>1.)
    top=y[crosses].max()
    body=s[crosses]
    edges=(body.min(),body.max())
    expected=(-.65,3.3535) if jump['id']==1 else (-depth/2,depth/2)
    assert abs(top-height)<.00005,(jump,top)
    assert abs(edges[0]-expected[0])<.00005 and abs(edges[1]-expected[1])<.00005,(jump,edges)
    return (jump['id'],len(solid),round(top,5),round(edges[0],5),round(edges[1],5),
            jump['samples'],jump['groundErrorMm'])


def facilities(folder):
    raw=folder.parent/'Survey'
    A=lambda names: np.concatenate([read_mesh(raw,n) for n in names])
    land=Surface(A(('base_lm00','base_lm01')))
    civil=sh.STRtree(sh.polygons(A(('base01','base02','base03','base04'))[:,:,:2]))
    # Compare each facility's design ground against the original surfaces.
    baseline={'Mini railway':-1.01517,'Miniature':-1.01517,'Fuchu local':-1.01517,
              'International':-.01413,'Exercise':-.01413,'Swings':-.3219,
              'Garden':-.3219,'Air':-.3219,'Market':-.58631,'Spring':-.58631,
              'Rose':-3.45173,'Vision':-.58631}
    rows=[]
    for name,lod,draw,color,walk,solid in hng(folder/'Park.bytes'):
        if not (name.startswith('04') or 'Rose' in name or 'Vision' in name):continue
        h=next(v for label,v in baseline.items() if name.split('| ')[1].startswith(label))
        # Include visual details and overhangs in plan-clearance tests.
        polygons=sh.polygons(draw[:,:,:2])
        d=sh.distance(polygons,civil.geometries[civil.nearest(polygons)])
        assert d.min()>.5,(name,d.min())
        p=np.unique(draw.reshape(-1,3),axis=0)
        low=p[p[:,2]<h-.0001]
        low_mm=high_mm=''
        if len(low):
            y,ok=sample_ground(land,low[:,:2])
            depth=(y[:,0]-low[:,2])*1000
            low_mm=round(depth.min(),3)
            high_mm=round(depth.max(),3)
            assert ok.all() and low_mm>0,(name,low_mm)
        rows.append([name,len(draw),round(d.min(),5),len(low),low_mm,high_mm])
    table(folder,'Civil.csv','name,visual_faces,clearance_m,buried_points,min_mm,max_mm',rows)
    print('Minimum plan clearance from original base01-04',min(r[2] for r in rows),
          'm. Buried vertex samples',sum(r[3] for r in rows))


def run(folder):
    site=json.loads((folder/'site.json').read_text(encoding='utf8'))
    profiles=[]
    chunks=[]
    colliders=[]
    displays=[(-90.41872,86.61323,6.,68.4),(129.90335,98.096005,2.,28.4)]
    clearances=np.full(len(displays),np.inf)
    for name,distance,draw,color,walk,solid in hng(folder/'Park.bytes'):
        assert name.startswith(('04 Tokyo | ','06 Infield | ')),name
        assert np.isfinite(draw).all()
        normal=np.cross(draw[:,1]-draw[:,0],draw[:,2]-draw[:,0])
        size=np.linalg.norm(normal,axis=1)
        assert size.min()>1.e-9,(name,size.min())
        if len(walk):
            # HNG2 winding is reversed after swapping the height and Z axes.
            assert (np.cross(walk[:,1]-walk[:,0],walk[:,2]-walk[:,0])[:,2]<0).all()
        if len(walk)+len(solid):
            physical=np.concatenate([walk,solid])
            visible=triset(draw)
            assert len(triset(physical))==len(physical) and triset(physical).issubset(visible),name
            colliders.append((name,solid))
        if 'hurdle' in name and name.endswith(('water','brush','bamboo')):
            index=int(name.split('hurdle ')[1].split()[0])
            profiles.append(profile(site['jumps'][index-1],solid))
        chunks.append([name,distance,len(draw),len(walk),len(solid),float(size.min())])
        # Conservative lower bound from each triangle's 2D envelope to
        # the screen enclosure and its rear maintenance ladder.
        for i,(x,z,degrees,w) in enumerate(displays):
            angle=np.radians(degrees)
            basis=np.array([[np.cos(angle),-np.sin(angle)],[np.sin(angle),np.cos(angle)]])
            p=(draw[:,:,:2]-[x,z])@basis
            gaps=np.maximum(np.maximum(p.min(1)-[w*.5,.25],[-w*.5,-5.4]-p.max(1)),0)
            clearances[i]=min(clearances[i],np.linalg.norm(gaps,axis=1).min())
    assert min(clearances)>1.,clearances
    assert sorted(r[0] for r in profiles)==list(range(1,9))
    table(folder,'Profiles.csv','id,solid_triangles,height,min_s,max_s,samples,ground_error_mm',sorted(profiles))
    table(folder,'Chunks.csv','name,distance,visible,walkable,solid,min_double_area',chunks)
    results=path_checks(folder,colliders)
    assert len(results)==6 and min(row[3] for row in results)>.5
    table(folder,'PathClearance.csv','run,points,length_m,clearance_m,closest',results)
    print('Chunks, visible faces, walkable faces, solid faces',len(chunks),
          *[sum(chunk[i] for chunk in chunks)for i in (2,3,4)])
    print('Screen minimum clearance m',clearances,'path length m',sum(r[2] for r in results))
    print('Profile height residuals below 0.05 mm. Every physical face has a visible counterpart.')



def player(folder,verification):
    site=json.loads((folder/'site.json').read_text(encoding='utf8'))
    flights=list(csv.DictReader((verification/'flight.csv').open()))
    grouped={}
    for name,lod,draw,*_ in hng(folder/'Park.bytes'):
        if 'hurdle ' not in name:continue
        number=int(name.split('hurdle ')[1].split()[0])
        grouped.setdefault(number,[]).append(draw)
    result=[]
    for jump in site['jumps']:
        number=jump['id']
        x,z,dx,dz,h,du,dv=jump['frame']
        front,rear=(-.65,3.35) if number==1 else (-jump['profile'][1]/2,jump['profile'][1]/2)
        surface=Surface(np.concatenate(grouped[number]))
        line=[r for r in flights if int(r['id'])==number and int(r['sign'])==1]
        assert line
        rows=[]
        for r in line:
            s=float(r['progress'])
            t=float(r['lateral'])
            if not front<=s<=rear:continue
            # Account for both lateral sign conventions. The smaller
            # clearance bounds the foot ray for a near-centre traversal.
            ground=[surface.elevation((x+s*dx-v*dz,z+s*dz+v*dx)) for v in (-t,t)]
            assert None not in ground
            rows.append((int(r['frame']),s,float(r['sole'])-max(ground)))
        passed=all(r['body']==r['head']==r['view']=='True' for r in line)
        assert passed and rows and min(r[2] for r in rows)>0
        result.append([number,len(line),len(rows),round(min(a[2] for a in rows),4),passed])
    table(folder,'FlightMargin.csv','id,frames,over_obstacle,lowest_sole_clearance_m,clear',result)
    print('Player samples',sum(r[1] for r in result),'occlusion, body and head checks true')
    print('Smallest sampled sole clearance vs rendered top m',min(r[3] for r in result))

    keys={'Train','Market','Garden','Barns','RoseWalk','Hackberry'}
    def data(name):
        with (verification/name).open(encoding='utf8') as fp:
            for row in csv.DictReader(fp):
                if row['run'] in keys:yield row
    walks=list(data('routes.csv'))
    assert len(walks)==6 and all(r['legs']==r['expected'] and r['ok']=='True' for r in walks)
    n=0
    for r in data('avatar.csv'):
        n+=1
        assert r['clear']==r['supported']==r['headClear']==r['viewClear']=='True',r
    assert n==sum(int(r['steps']) for r in walks)
    print('Walk samples',n,'legs',sum(int(r['legs']) for r in walks),
          'distance m',round(sum(float(r['distance']) for r in walks),4))


if __name__=='__main__':
    run(Path(sys.argv[1])/'Park')
    facilities(Path(sys.argv[1])/'Park')
    if len(sys.argv)>2:
        player(Path(sys.argv[1])/'Park',Path(sys.argv[2]))
