"""Read-only stand check in Blender, -- <QA root> [asset directory].
Verify production floor and shell overlap along each planned walking direction.
The Player independently checks body, animated head, follow camera and foot.
"""
import json, csv, numpy as np, math, struct, sys, gzip
from pathlib import Path
from mathutils.bvhtree import BVHTree
from mathutils import Vector
argv=sys.argv[sys.argv.index('--')+1:]
base=Path(argv[0])/'Stand'
src=Path(argv[1]) if len(argv)>1 and not argv[1].startswith('--') else Path(__file__).resolve().parents[1]/'Assets'/'Resources'/'Chukyo'/'Stand'
def build_trees():
    vertices=[[],[]];triangles=[[],[]];index=[[],[]]
    with gzip.open(src/'District.bytes','rb') as f:
        magic,count=struct.unpack('<4si',f.read(8))
        assert magic==b'HNG2'
        for _ in range(count):
            n,l,v,t,_=struct.unpack('<5i',f.read(20))
            name=f.read(n).decode()
            f.read(28*v+t*4)
            for k in (0,1):
                nv,nt=struct.unpack('<2i',f.read(8))
                verts=np.frombuffer(f.read(12*nv),'<f4').reshape(-1,3)
                faces=np.frombuffer(f.read(4*nt),'<i4').reshape(-1,3)
                if not nv:continue
                # Unity -> Blender. Pack horizontal pairs first.
                triangles[k].extend((faces[:,[0,2,1]]+len(vertices[k])).tolist())
                vertices[k].extend(verts[:,[0,2,1]].tolist())
                index[k].extend([name]*(nt//3))
    # Include retained stock floors, rails and the native shelter columns.
    # Run the same topology partition as the Player. Survey input is read-only.
    trim={cut['mesh']:cut for cut in json.loads((src/'Binding.json').read_text(encoding='utf-8-sig'))['trim']}
    for name in ('base01','base04','base_lm00','base_lm01'):
        v=np.loadtxt(base.parent/'Survey'/(name+'-triangles.csv'),delimiter=',',skiprows=1)[:,1:].reshape(-1,3,5)[:,:,[0,2,1]]
        keep=np.ones(len(v),dtype=bool)
        if name in trim:
            spec=trim[name]
            assert len(v)==spec['count']
            for a,b in zip(spec['spans'][::2],spec['spans'][1::2]):keep[a:b+1]=False
        v=v[keep][:,[0,2,1]]
        n=np.cross(v[:,1]-v[:,0],v[:,2]-v[:,0])
        flat=(n[:,2]>.81*np.linalg.norm(n,axis=1))&((v[:,:,2].max(1)<.48) | name.startswith('base_lm'))
        for k,g in enumerate((flat,~flat)):
            chosen=v[g].reshape(-1,3)
            triangles[k].extend((np.arange(len(chosen)).reshape(-1,3)+len(vertices[k])).tolist())
            vertices[k].extend(chosen.tolist())
            index[k].extend([name]*(len(chosen)//3))
    return [(BVHTree.FromPolygons(v,t,all_triangles=True),a) for v,t,a in zip(vertices,triangles,index)]
(ground,labels),(solid,walls)=build_trees()
paths={}
plan=Path(argv[2]) if len(argv)>2 else src/'links.csv'
with plan.open(encoding='utf8') as f:
    for row in csv.DictReader(f):paths.setdefault(row['run'],[]).append(Vector([float(row[k]) for k in ('x','z','y')]))
def check(route,pts):
    feet=pts[0].z
    samples=0;delta=0.
    for leg,(a,b) in enumerate(zip(pts,pts[1:])):
        steps=math.ceil((a-b).length/.091)
        for j in range(steps+1):
            p=a.lerp(b,j/steps)
            hit,n,id,_=ground.ray_cast(Vector((p.x,p.y,feet+.285)),Vector((0,0,-1)),.58)
            if hit is None or n.z<.8:return ('ground',leg,tuple(p),feet)
            delta=max(delta,abs(hit.z-feet))
            feet=hit.z
            samples+=1
            for h in (.28,.43,.65,.88,1.1,1.32,1.5):
                point,_,id,dist=solid.find_nearest(hit+Vector((0,0,h)),.302)
                if id is not None:return ('collision',leg,tuple(hit),h,walls[id],dist,tuple(point))
        if abs(b.z-feet)>.27:return ('level',leg,b,feet)
    return ('clear',samples,round(delta,5))
bad=0
with ((base if len(argv)<=2 else plan.parent)/'geometry.csv').open('w',encoding='utf8',newline='') as f:
    w=csv.writer(f)
    w.writerow(('route','result','samples_or_leg','max_height_or_position','detail'))
    for name,pts in paths.items():
        for direction,sequence in [('out',pts),('back',pts[::-1])]:
            ident=name+'-'+direction
            result=check(ident,sequence)
            w.writerow([ident,*result[:3],str(result[3:])])
            if result[0]!='clear':print(ident,result);bad+=1
print('STAND_QA',len(paths)*2,'directions',bad,'geometry warnings')
if bad:raise ValueError("Review geometry.csv before exporting the stand")
