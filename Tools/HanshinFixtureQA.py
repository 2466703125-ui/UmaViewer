"""Recheck island candidates against their real supporting meshes.
For separate near-detail batches a same-batch test misses the parent surface.
Run after the Blender game-profile reports, with the full .blend open.
"""
import bpy,csv,json,collections,numpy as np
from mathutils.bvhtree import BVHTree
from mathutils import Vector
from pathlib import Path
qa=Path(bpy.data.filepath).parent
with (qa/"Fixtures.csv").open('w',newline='',encoding='utf-8') as f:
    w=csv.writer(f);w.writerow(['object','x','z','height','vertices','material','nearVertexGapMm','span','planar','support','verified'])
    for src in sorted(qa.glob("blender-qa-*.json")):
        data=json.loads(src.read_text(encoding="utf-8"))
        if not data['floating']:continue
        name=data['floating'][0]['object']
        if not name.startswith('04 Vision'):continue
        o=bpy.data.objects[name]
        me=o.data
        verts=[o.matrix_world@p.co for p in me.vertices]
        parent=list(range(len(verts)))
        def root(i):
            while parent[i]!=i:
                parent[i]=parent[parent[i]];i=parent[i]
            return i
        for e in me.edges:
            i,j=e.vertices;parent[root(i)]=root(j)
        groups=collections.defaultdict(list)
        for i in range(len(verts)):groups[root(i)].append(i)
        faces=[tuple(p.vertices) for p in me.polygons]
        owner=[root(v[0]) for v in faces]
        mat={k:me.materials[p.material_index].name for k,p in zip(owner,me.polygons)}
        keys=collections.defaultdict(list)
        for r,g in groups.items():
            xyz=list(zip(*(verts[i] for i in g)));a=Vector([min(v) for v in xyz]);b=Vector([max(v) for v in xyz])
            keys[len(g)].append(((a+b)*.5,r,(b-a).length))
        tree=BVHTree.FromPolygons(verts,faces)
        support={'LED cooling fins and head plates':'display returns','service grating':'display returns',
                 'arcade fittings':'rear arcade'}.get(name.split(' | ')[-1])
        seated=set()
        if support:
            host=bpy.data.objects['04 Vision | '+support]
            parentBvh=BVHTree.FromPolygons([host.matrix_world@p.co for p in host.data.vertices],
                                      [tuple(p.vertices) for p in host.data.polygons])
            seated={owner[i] for i,j in tree.overlap(parentBvh)}
        for rec in data['floating']:
            nv=rec['island_verts'];p=Vector(rec['center'])
            mid,k,span=min(keys[nv],key=lambda g:(g[0]-p).length)
            assert (mid-p).length<.002
            pts=groups[k];gap=.1001
            for i in pts:
                for pt,n,j,d in tree.find_nearest_range(verts[i],gap):
                    if owner[j]!=k:gap=min(gap,d)
            pp=np.array([tuple(verts[i]) for i in pts]);pp-=pp.mean(axis=0)
            axes=np.linalg.svd(pp,full_matrices=False)[2]
            flat=np.max(np.abs(pp@axes[-1]))<.0001
            w.writerow([name,*rec['center'],nv,mat[k],round(gap*1000,3),round(span,3),flat,support, k in seated or flat and gap<.032])
        print(name,len(data['floating']))
