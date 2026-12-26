"""Blender -b -t 4 --factory-startup -P Tools/KyotoParkCheck.py -- <qa>.
Use --crossing-only after QA to check the two service tunnels instead.
Check standalone topology, HNG2 round-trip, hurdle silhouette and clear routes.
These are geometric preflights. Only the player tests exercise the character.
"""
import bpy
import csv
import gzip
import json
import sys
import numpy as np
from pathlib import Path
from mathutils import Vector as V
from mathutils.bvhtree import BVHTree


def load(name):
    path=Path(__file__).resolve().parent/name
    exec(compile(path.read_text(encoding='utf-8-sig'),str(path),'exec'),d)


def triangles(obj):
    m=obj.data
    m.calc_loop_triangles()
    verts=np.empty((len(m.vertices),3),dtype='f')
    m.vertices.foreach_get('co',verts.ravel())
    indices=np.empty((len(m.loop_triangles),3),dtype='i')
    m.loop_triangles.foreach_get('vertices',indices.ravel())
    faces=np.empty(len(m.loop_triangles),dtype='i')
    m.loop_triangles.foreach_get('polygon_index',faces)
    flags=np.empty(len(m.polygons),dtype='i')
    m.attributes['Surface'].data.foreach_get('value',flags)
    assert np.isfinite(verts).all() and np.isin(flags,[0,1,2]).all(),obj.name
    return verts,indices,flags[faces]


def topology():
    report=[]
    parts=[]
    for ob in sorted(bpy.context.scene.objects,key=lambda o:o.name):
        if ob.type!='MESH' or not ob.get('Hanshin'):continue
        verts,ix,flags=triangles(ob)
        a,b,c=np.swapaxes(verts[ix],0,1)
        area=np.linalg.norm(np.cross(b-a,c-a),axis=1)*.5
        bad=area<1.e-9
        assert not np.any(bad&(flags!=0)),(ob.name,int(bad.sum()))
        assert not ob['Distance'] or not np.any(flags),ob.name
        report.append((ob.name,len(verts),len(ix),int(bad.sum()),int(sum(flags==1)),int(sum(flags==2)),ob['Distance']))
        if (flags==2).any():
            parts.extend(verts[ix[flags==2]].reshape(-1,3).tolist())
    print('PARK total groups/vertices/tri/small/walk/solid:',len(report),
          np.array([r[1:6] for r in report]).sum(0).tolist(),flush=True)
    with (folder/'objects.csv').open('w',encoding='utf8',newline='') as f:
        w=csv.writer(f)
        w.writerow(('name','vertices','triangles','tiny','walk','solid','distance'))
        w.writerows(report)
    return BVHTree.FromPolygons(parts,range_triangles(len(parts)),all_triangles=True)


def range_triangles(n):
    return np.arange(n).reshape(-1,3).tolist()


def profiles():
    data=json.loads((folder/'site.json').read_text(encoding='utf8'))
    profiles=[]
    for item in data['jumps']:
        i=item['id']
        if i>8:continue
        ob=next(ob for ob in bpy.context.scene.objects if f'hurdle {i:02} ' in ob.name and not ob['Distance'])
        pts,ix,flags=triangles(ob)
        tree=BVHTree.FromPolygons(pts.tolist(),ix[flags==2].tolist(),all_triangles=True)
        align=d['kyoto_at'](item['frame'])
        h,depth,trim=item['profile']
        for v in np.linspace(.645-item['half'],item['half']-.645,13):
            p=tree.ray_cast(align(0,v,2.5),(0,0,-1),3)[0]
            measured=p.z-align(0,v,0).z
            assert abs(measured-h)<.001,(i,v,measured,h)
            length=0
            for s in (-1,1):
                start=align(s*4,v,.062)
                delta=align(0,v,.062)-start
                hit=tree.ray_cast(start,delta.normalized(),delta.length)[0]
                assert hit is not None,(i,s,v)
                length+=(hit-align(0,v,.062)).xy.length
            assert abs(length-depth)<.016,(i,v,length)
            profiles.append((i,v,measured,length))
    with (folder/'profile-check.csv').open('w',encoding='utf8',newline='') as f:
        w=csv.writer(f)
        w.writerow(('id','across','height','overallDepth'))
        w.writerows(profiles)
    print('CHECKED',len(profiles),'jump cross sections',flush=True)


def routes(tree):
    paths={}
    with (folder/'routes.csv').open(encoding='utf8') as f:
        for row in csv.DictReader(f):
            paths.setdefault(row['run'],[]).append(V(tuple(float(row[k]) for k in ['x','z','y'])))
    for name,pts in paths.items():
        distance=0
        closest=10
        for p,q in zip(pts,pts[1:]):
            distance+=(q-p).length
            for f in np.linspace(0,1,int((q-p).length/.12)+2):
                for step in (.31,.57,.86,1.15,1.45,1.68):
                    spot=p.lerp(q,f)+V((0,0,step))
                    _,_,_,gap=tree.find_nearest(spot,closest)
                    if gap is not None:closest=min(closest,gap)
        print(name,'surface m',round(distance,2),'nearest solid',round(closest,4),flush=True)
        assert closest>.285,(name,closest)


def crossing_sections(tree,d,folder):
    surfaces=[]
    for ob in bpy.context.scene.objects:
        if ob.type!='MESH':continue
        v,ix,f=triangles(ob)
        surfaces.extend(v[ix[f==1]].reshape(-1,3).tolist())
    walk=BVHTree.FromPolygons(surfaces,range_triangles(len(surfaces)),all_triangles=True)
    paths={}
    with (folder/'routes.csv').open(encoding='utf8') as src:
        for row in csv.DictReader(src):
            paths.setdefault(row['run'],[]).append(V(tuple(float(row[k]) for k in 'xzy')))
    with (folder/'clearance.csv').open('w',encoding='utf8',newline='') as file:
        writer=csv.writer(file)
        writer.writerow(('run','samples','minClearance','maxGroundError'))
        for name,pts in paths.items():
            samples=0
            error=0
            gap=5.
            for a,b in zip(pts[1:-2],pts[2:-1]):
                for f in np.linspace(.002,.998,int(np.ceil((b-a).length/.1))):
                    q=a.lerp(b,f)
                    hit=walk.ray_cast(q+V((0,0,.25)),(0,0,-1),.45)[0]
                    assert hit is not None,(q,name)
                    error=max(error,abs(hit.z-q.z))
                    roof=tree.ray_cast(hit+V((0,0,.2)),(0,0,1),5.)[0]
                    if roof:gap=min(gap,roof.z-hit.z)
                    samples+=1
            print(name,'supported',samples,'min clearance',gap,'floor deviation',error)
            writer.writerow((name,samples,round(gap,6),round(error,6)))
            assert gap>2.3 and error<.05


if __name__=='__main__':
    qa=Path(sys.argv[sys.argv.index('--')+1])
    tunnel='--crossing-only' in sys.argv
    part='Crossing' if tunnel else 'Park'
    folder=qa/('Horse' if tunnel else 'Park')
    d={'__name__':'kyoto_check','crowns':[]}
    load('HanshinBlender.py')
    load('HanshinVision.py')
    load('Kyoto'+part+'.py')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc=bpy.context.scene
    sc.unit_settings.system='METRIC'
    sc.render.resolution_x=2560
    sc.render.resolution_y=1440
    sc.render.resolution_percentage=100
    bpy.context.preferences.filepaths.save_version=0
    d.update(U=1,N=0,jp=bpy.data.fonts.load('C:/Windows/Fonts/YuGothB.ttc'),
             latin=bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf'),binary=folder/(part+'.bytes'))
    d['build_kyoto_'+part.lower()](qa)
    d['flush']()
    bpy.context.view_layer.update()
    d['export']()
    first=gzip.open(d['binary'],'rb').read()
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/(part+'.blend')),compress=True)
    bpy.ops.wm.open_mainfile(filepath=str(folder/(part+'.blend')))
    d['export']()
    assert first==gzip.open(d['binary'],'rb').read()
    tree=topology()
    if tunnel:crossing_sections(tree,d,folder)
    else:profiles()
    routes(tree)
    print('KYOTO_'+part.upper()+'_OK',flush=True)
