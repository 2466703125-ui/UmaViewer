"""Blender 5.2 check of the isolated Park layer.
Run Blender --background Park.blend --python-exit-code 4 --python TokyoParkSupports.py -- <QA root>.
Tests use the saved meshes including geometry shared with the HNG2 exporter.
"""
from pathlib import Path
import sys
import csv

import bpy
import numpy as np
from mathutils.bvhtree import BVHTree
from mathutils import Vector

qa=Path(sys.argv[sys.argv.index('--')+1])
folder=qa/'Park'
scene=bpy.context.scene.objects
up=Vector((0,0,1))


def bvh(mesh,faces=None):
    if faces is None:
        faces=[tuple(p.vertices) for p in mesh.polygons]
    return BVHTree.FromPolygons([v.co for v in mesh.vertices],faces)


def leaf_distances(mesh,tree,start):
    assert (len(mesh.vertices)-start)%5==0
    return [tree.find_nearest(mesh.vertices[i].co)[-1] for i in range(start,len(mesh.vertices),5)]


def flowers(mesh,tree):
    # Blossom groups have seven vertices, ten faces, flower material 19.
    colors={'H19-'+c for c in ('d95373','eda5ad','bc394b','f0c989','e9615d','ffd5b7')}
    count=sum(mesh.materials[p.material_index].name in colors for p in mesh.polygons)
    assert count%10==0
    end=count//10*7
    return [tree.find_nearest(mesh.vertices[i].co)[-1] for i in range(0,end,7)],end


def cane_tips(mesh,tree):
    # Each interior stalk starts 98 mm below the solid top of the pack.
    caps=[p for p in mesh.polygons if len(p.vertices)==5]
    assert len(caps)%2==0
    ds=[]
    for p in caps[::2]:
        hits=[tree.ray_cast(mesh.vertices[i].co,up,.17)[0] for i in p.vertices]
        ds.append(1. if any(y is None for y in hits) else 0.)
    return ds


def bindings():
    with (folder/'Bindings.csv').open('w',encoding='utf8',newline='') as out:
        report=csv.writer(out)
        report.writerow(['object','parent','detail','items','p95_mm','max_mm','outside'])
        total={}
        outside=0
        for obj in scene:
            name=obj.name
            if not name.startswith('06 Infield | '):continue
            if 'spring tips' in name:parent=name.replace('spring tips','clipped foliage')
            elif 'Fuchu leaves' in name:parent=name.replace('Fuchu leaves','Fuchu copse')
            elif 'Okeyaki filigree' in name:parent=name.replace('filigree','landmark')
            elif name.endswith('canes'):parent=name.replace('canes','bamboo')
            elif name.endswith('tunnel petals'):parent=name.replace('tunnel petals','tunnel')
            elif name.endswith('Vision petals'):parent=name.replace('Vision petals','Vision garden')
            else:continue
            assert obj.matrix_world==scene[parent].matrix_world
            tree=bvh(scene[parent].data)
            rows=[]
            me=obj.data
            start=0
            if name.endswith('canes'):
                rows.append(('cane',cane_tips(me,tree)))
            else:
                if name.endswith('petals'):
                    ds,start=flowers(me,tree)
                    rows.append(('blossom',ds))
                rows.append(('leaf',leaf_distances(me,tree,start)))
            for detail,ds in rows:
                n=sum(d>.028 for d in ds)
                report.writerow([name,parent,detail,len(ds),round(1000*np.percentile(ds,95),4),round(1000*max(ds),4),n])
                total[detail]=total.get(detail,0)+len(ds)
                outside+=n
        print('Attachments',total,'failed',outside)
        assert outside==0 and total['cane']>1500 and total['leaf']>10000 and total['blossom']>1500


def plants():
    land=[]
    for name in ('base_lm00','base_lm01'):
        a=np.loadtxt(qa/'Survey'/(name+'-triangles.csv'),delimiter=',',skiprows=1)[:,1:]
        land.append(a.reshape(-1,5)[:,[0,2,1]])
    pts=np.concatenate(land)
    geo=BVHTree.FromPolygons(pts.tolist(),np.arange(len(pts)).reshape(-1,3).tolist(),all_triangles=True)
    colors={'H18-456b38','H18-799349','H18-586e35','H18-3a602f'}
    depths=[]
    with (folder/'Grounded.csv').open('w',encoding='utf8',newline='') as out:
        report=csv.writer(out)
        report.writerow(['name','x','z','base','ground','buried_mm'])
        for obj in scene:
            if not obj.name.startswith('06 Infield | Fuchu copse'):continue
            me=obj.data
            indices=sorted({k for p in me.polygons if me.materials[p.material_index].name in colors for k in p.vertices})
            for group in np.array(indices).reshape(-1,26):
                assert group[-1]-group[0]==25
                p=min((obj.matrix_world@me.vertices[int(k)].co for k in group),key=lambda p:p.z)
                hit=geo.ray_cast(p+up*.45,-up,.9)[0]
                assert hit is not None,(obj.name,p)
                depth=round(1000*(hit.z-p.z),4)
                depths.append(depth)
                report.writerow([obj.name,round(p.x,5),round(p.y,5),round(p.z,5),round(hit.z,5),depth])
    print('Ground cover embed depths (mm)',len(depths),min(depths),max(depths))
    assert len(depths)==83*7 and min(depths)>0


def plates():
    levels=[]
    with (folder/'SignFaces.csv').open('w',encoding='utf8',newline='') as out:
        report=csv.writer(out)
        report.writerow(['name','digit_vertices','min_mm','max_mm'])
        for obj in scene:
            if not obj.name.startswith('06 Infield | hurdle ') or not obj.name.endswith(('water','brush','bamboo')):continue
            me=obj.data
            backing=[tuple(p.vertices) for p in me.polygons if me.materials[p.material_index].name=='H00-142f30']
            tree=bvh(me,backing)
            ids={k for p in me.polygons if len(p.vertices)==3 and me.materials[p.material_index].name=='H00-e3e4da' for k in p.vertices}
            ds=[tree.find_nearest(me.vertices[k].co)[-1]*1000 for k in ids]
            report.writerow([obj.name,len(ids),round(min(ds),3),round(max(ds),3)])
            levels.append((min(ds),max(ds)))
    print('Number plates',len(levels),'offsets (mm)',min(v[0] for v in levels),max(v[1] for v in levels))
    assert len(levels)==8 and all(a>2.35 and b<2.65 for a,b in levels)


if __name__=='__main__':
    plates()
    plants()
    bindings()
