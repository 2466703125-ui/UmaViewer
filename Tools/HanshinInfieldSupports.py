"""Audit near detail against the actual parent LOD.
Run with Hanshin-Full.blend open, optionally pass -- <Refinement directory>. Solid shafts and caps are integral to the
fence collision section. Leaf roots are recessed by 14 mm for close views.
"""
from pathlib import Path
import bpy,csv,numpy as np,sys
from mathutils.bvhtree import BVHTree
from mathutils import Vector
root=Path(bpy.data.filepath).parent
scene=bpy.context.scene.objects
with open(root/'Bindings.csv','w',newline='') as out:
    data=csv.writer(out)
    data.writerow(['object','parent','items','p95mm','maxmm','outside'])
    for o in scene:
        name=o.name
        if not name.startswith("06 Infield | "):continue
        if 'spring tips' in name:parent=name.replace('spring tips','clipped foliage')
        elif 'canopy and seed heads' in name:parent=name.replace('canopy and seed heads','copse')
        elif 'fasteners and wattle' in name and name[13:15] in ('05','06'):
            parent=name.replace('fasteners and wattle','bamboo')
        else:continue
        mesh=scene[parent].data
        tree=BVHTree.FromPolygons([v.co for v in mesh.vertices],[p.vertices[:] for p in mesh.polygons])
        ds=[]
        if 'fasteners' in name:
            # Each five-sided exposed cane tip grows from inside the closed
            # stem pack. Check the five base corners against the pack's cap.
            me=o.data
            n=0
            for p in me.polygons:
                if len(p.vertices)!=5 or abs(p.normal.z)<.92:continue
                n+=1
                if n%2==0:continue
                supported=all(tree.ray_cast(me.vertices[i].co,Vector((0,0,1)),.17)[0] is not None for i in p.vertices)
                ds.append(0. if supported else 1.)
            assert len(ds)==1344,(name,len(ds))
        else:
            assert len(o.data.vertices)%5==0
            for i in range(0,len(o.data.vertices),5):
                q=o.data.vertices[i].co
                ds.append(tree.find_nearest(q)[-1])
        data.writerow([name,parent,len(ds),round(np.percentile(ds,95)*1000,3),round(max(ds)*1000,3),sum(x>.028 for x in ds)])
print('LOD bindings written',flush=True)

# The native survey is not represented by the Blender context proxies.
# Check each planted clump against the actual triangles in Unity space.
if '--' in sys.argv:
    raw=Path(sys.argv[sys.argv.index('--')+1])
    land=[]
    for name in ('base_lm00','base_lm01'):
        a=np.loadtxt(raw/(name+'-triangles.csv'),delimiter=',',skiprows=1)[:,1:]
        land.append(a.reshape(-1,5)[:,[0,2,1]])
    pts=np.concatenate(land)
    geo=BVHTree.FromPolygons(pts.tolist(),np.arange(len(pts)).reshape(-1,3).tolist(),all_triangles=True)
    mats={'H18-3f5736','H18-748333','H18-547d32','H18-60743d'}
    with (root/'Grounded.csv').open('w',newline='') as f:
        w=csv.writer(f)
        w.writerow(['object','x','z','base','ground','buried_mm'])
        readings=[]
        for o in scene:
            if not o.name.startswith('06 Infield | copse '):continue
            m=o.data
            idx=sorted({k for p in m.polygons if m.materials[p.material_index].name in mats for k in p.vertices})
            assert len(idx)%26==0
            for group in np.array(idx).reshape(-1,26):
                assert group[-1]-group[0]==25
                p=min((o.matrix_world@m.vertices[int(k)].co for k in group),key=lambda a:a.z)
                hit=geo.ray_cast(p+Vector((0,0,.45)),Vector((0,0,-1)),.9)[0]
                assert hit is not None,(o.name,p)
                mm=round(1000*(hit.z-p.z),3)
                readings.append(mm)
                w.writerow([o.name,round(p.x,5),round(p.y,5),round(p.z,5),round(hit.z,5),mm])
        print('Ground cover count, min/max embed mm',len(readings),min(readings),max(readings))
        assert len(readings)==86*7 and min(readings)>0
    # The digit meshes sit a deliberate 2.5 mm above a dark backing.
    with (root/'SignFaces.csv').open('w',newline='') as f:
        w=csv.writer(f);w.writerow(['object','digit_vertices','min_mm','max_mm'])
        for o in scene:
            if not o.name.startswith('06 Infield | ') or not o.name.endswith((' brush',' bamboo')):continue
            m=o.data
            boards=[tuple(p.vertices) for p in m.polygons if m.materials[p.material_index].name=='H00-192f31']
            tree=BVHTree.FromPolygons([v.co for v in m.vertices],boards)
            ids={k for p in m.polygons if len(p.vertices)==3 and m.materials[p.material_index].name=='H00-e3e4da' for k in p.vertices}
            offsets=[tree.find_nearest(m.vertices[k].co)[-1]*1000 for k in ids]
            assert ids and min(offsets)>2.35 and max(offsets)<2.65,(o.name,len(ids),min(offsets),max(offsets))
            w.writerow([o.name,len(ids),round(min(offsets),3),round(max(offsets),3)])
    print('Number plates checked',flush=True)
