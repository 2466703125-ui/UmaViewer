"""Kyoto 10008 outer course planting. Two independent entry points.

py -B Tools/KyotoGroves.py QA_DIR
    Fit root positions to the local native + registered district surfaces.
Blender build_kyoto_groves(qa)
    Build editable trunk shells, branches and leaves via HanshinBlender.
No imported tree assets. The input inventory provides anchors only.
"""
import csv
import json
from pathlib import Path

import numpy as np


def fit_kyoto_groves(qa):
    import shapely as sh
    from scipy.spatial import cKDTree
    from KyotoTrackSurvey import Surface, tri

    geo = qa/'Geodata'
    raw = qa/'Survey'
    district = json.loads((geo/'district.json').read_text(encoding='utf8'))
    terrain = np.load(geo/'land.npz')
    vertices = terrain['v'].astype(float)
    cells = terrain['faces']
    keep = (abs(vertices[:,0])<750.) & (abs(vertices[:,1])<450.)
    city = vertices[cells[keep[cells].all(1)]]
    stock = np.vstack([tri(raw,'base_lm00'),tri(raw,'base_lm01')])[:,:,[0,2,1]]
    # Use only well-defined plan triangles; do not snap to the tops of buildings.
    ground = np.concatenate([stock,city])
    plan = sh.polygons(ground[:,:,:2])
    ok = sh.area(plan)>.00001
    ground = ground[ok]
    index = sh.STRtree(plan[ok])

    def top(x,z):
        spans = ground[index.query(sh.Point(x,z),predicate='intersects')]
        if not len(spans):
            return np.nan
        a,b,c = spans.transpose(1,0,2)
        u,v = b-a,c-a
        dx,dz = x-a[:,0],z-a[:,1]
        ratio = u[:,0]*v[:,1]-u[:,1]*v[:,0]
        return np.max(a[:,2]+(u[:,2]*(dx*v[:,1]-dz*v[:,0])+v[:,2]*(dz*u[:,0]-dx*u[:,1]))/ratio)

    t = Surface(raw,'turf').islands[0]
    d = Surface(raw,'dirt').islands[0]
    # Fill holes only for rejecting the infield, including C3 median.
    no_track = sh.union_all([sh.Polygon(t.exterior),sh.Polygon(d.exterior)])
    hazards = [sh.Polygon(p) for _,p,_,_ in district['buildings'] if len(p)>2]
    for tag,line in district['streets']:
        if len(line)>1:
            half = {'rail':1.8,'trunk':6.4,'primary':5.4,'secondary':4.4,'tertiary':3.8}.get(tag,2.6)
            hazards.append(sh.LineString(np.asarray(line)[:,:2]).buffer(half))
    hazards.extend(sh.Polygon(p) for p in district['water'] if len(p)>2)
    for i in range(1,5):
        shells = tri(raw,f'base0{i}')[:,:,[0,2]]
        hazards.extend(sh.linestrings(np.concatenate([shells,shells[:,:1]],axis=1)))
    avoid = sh.STRtree(hazards)
    with (raw/'mesh-inventory.csv').open(encoding='utf-8-sig') as stream:
        original = [r for r in csv.DictReader(stream) if r['name'].startswith('tree')]
    with (qa/'Track'/'starts.csv').open(encoding='utf8') as stream:
        starts = np.array([(float(r['x']),float(r['z'])) for r in csv.DictReader(stream)])
    stalls = cKDTree(starts)

    seeds = np.random.default_rng(50008)
    known = [(float(r['centerx']),float(r['centerz']),float(r['sizey']),r['name']) for r in original]
    # Irregular clumps beyond the rail. Trackside openings and railway
    # approaches take priority over species counts or regular spacing.
    probes = []
    for ring,sparsity in ((13.,10.),(24.,12.),(39.,14.),(56.,18.),(79.,25.)):
        edge = no_track.buffer(ring).exterior
        count = int(edge.length/sparsity)
        p = sh.get_coordinates(sh.line_interpolate_point(edge,np.arange(count)*edge.length/count))
        p += seeds.uniform(-.35,.35,p.shape)*sparsity
        probes.extend((x,z,0.,'') for x,z in p)
    seeds.shuffle(probes)
    trees = []
    def add(x,z,size,label):
        u,n = .98836151*x-.15212339*z,.15212339*x+.98836151*z
        # Conservative setbacks at the station, paddock and stand portals.
        if n>132. and -508.<u<134. or z>234. or z>108. and x>285.:
            return
        pt = sh.Point(x,z)
        gap = pt.distance(no_track)
        if gap<9. or gap>92. or stalls.query([x,z])[0]<10.:
            return
        if (x>260. and z>60.) or (x>126. and z>141.):
            return
        # Use the inventory's distribution, but cap oversized background
        # cards. New groups are biased towards tall outer evergreen belts.
        tall = ('_D' in label or '_B' in label or (not label and seeds.random()<.31))
        kind = 1 if tall else (2 if seeds.random()<.14 else 0)
        h = (np.clip(size*.79,6.7,18.) if label else
             seeds.uniform(11.,17.8) if tall else seeds.uniform(6.4,13.8))
        radius = min(h*(.214 if tall else .349),5.55)
        if gap-radius<5. or len(avoid.query(pt,predicate='dwithin',distance=radius+.35)):
            return
        if any((x-a)**2+(z-b)**2 < (.88*(radius+rr)+1.95)**2 for a,b,_,_,_,rr,_ in trees):
            return
        y = top(x,z)
        if not np.isfinite(y) or y>9. or y< -6.:
            return
        side = np.array([top(x+dx,z+dz) for dx,dz in ((.42,0.),(-.42,0.),(0.,.42),(0.,-.42))])
        if not np.isfinite(side).all() or np.max(abs(side-y))>.16:
            return
        trees.append([round(x,5),round(z,5),round(y,5),round(float(h),3),kind,round(radius,4),label])
    for item in known+probes:
        add(*item)
        if len(trees)>=335:
            break
    assert len(trees)>90
    trees.sort(key=lambda p:(int(p[0]//93),int(p[1]//93),p[0]))
    p = np.array([r[:2] for r in trees])
    clear = sh.distance(sh.points(p),no_track)
    print('YODO_GROVES_FIT',len(trees),'stock',sum(bool(r[-1]) for r in trees),'inventory',len(original),
          'root_gap',round(min(clear),3),'start_gap',round(min(stalls.query(p)[0]),3))
    print('perimeter',np.histogram2d(p[:,0],p[:,1],bins=[8,4])[0].astype(int))
    (geo/'groves.json').write_text(json.dumps(trees,ensure_ascii=False),encoding='utf8')


if __name__=='__main__':
    import sys
    fit_kyoto_groves(Path(sys.argv[1]))


# Blender entry. The parent loader supplies the same section, mesh, prism,
# tube and crown primitives as the other courses. This layer uses world X,Z.
def build_kyoto_groves(qa):
    from collections import defaultdict
    groups = defaultdict(list)
    for row in json.loads((qa/'Geodata'/'groves.json').read_text(encoding='utf8')):
        groups[int(row[0]//98),int(row[1]//98)].append(row)
    palettes = [
        [0x3c6037,0x466b3b,0x547843,0x617f41,0x6f8a45,0x718941],
        [0x284a40,0x325540,0x3c6249,0x346347,0x446e51,0x557a54],
        [0x587036,0x75813a,0x86883a,0x998b40,0xab803c,0xba8746],
    ]
    barks = [(0x675442,25),(0x51463b,25),(0x645743,25)]

    def taper(a,b,r,s,col,solid):
        phase = rng.uniform(0.,pi)
        def ring(q,width):
            return [q+V((cos(phase+i*pi*.25)*width,sin(phase+i*pi*.25)*width,0.))
                    for i in range(8)]
        prism(ring(a,r),ring(b,s),col,solid)

    def tree(row):
        x,z,y,h,kind,r,label = row
        rng.seed(137891+int(x*100.)*139+int(z*100.))
        bark = barks[kind]
        phase = rng.uniform(0.,pi*2.)
        stem = min(.33,max(.14,h*rng.uniform(.016,.023)))
        root = V((x,z,y))
        lean = V((cos(phase),sin(phase),0.))*stem
        fork = root+Z*max(2.65,h*.32)+lean*.35
        # The two tapering trunk sections carry the solid surface. The
        # lowest branch clears the movement envelope at its outer end.
        taper(root-Z*.21,fork,stem*1.28,stem*.87,bark,2)
        taper(fork,root+Z*(h*.79)+lean,stem*.87,stem*.22,bark,2)
        tint = rng.randrange(2)-1
        palette = palettes[kind]
        for k in range(8):
            t = k/7.
            a = phase+2.399963*k+rng.uniform(-.23,.23)
            radial = V((cos(a),sin(a),0))
            run = r*.58*sqrt(1.-t)*rng.uniform(.82,1.11)
            height = h*((.40 if kind==1 else .54)+t*(.51 if kind==1 else .36))
            span = r*rng.uniform(.365,.49)*(1.-.25*t if kind==1 else 1.)
            tip = root+lean*(.8+t*.23)+radial*run+Z*max(height,2.65+span*.82)
            joint = fork.lerp(root+lean+Z*h*.76,t*.78)
            shoulder = joint.lerp(tip,.52)+V((-sin(a),cos(a),0))*stem*.8
            tube(joint,shoulder,stem*.84,bark,0,5)
            tube(shoulder,tip,stem*.41,bark,0,4)
            shade = int(np.clip(round(t*3.4)+rng.randrange(3)+tint,0,5))
            crown(*tip,span,palette[shade])
        return root,stem,bark,kind

    def details(saved,tips):
        root,w,bark,kind = saved
        for j in range(4):
            a = j*pi*.5+rng.random()*.39
            v = V((cos(a),sin(a),0.))
            tube(root+Z*w*2.7+v*w*.86,root+v*w*1.54-Z*.077,w*.44,bark,0,5)
        palette = palettes[kind]
        for pts,ix,r in tips:
            mid = (pts[0]+pts[-1])*.5
            for _ in range(5):
                face = rng.choice(ix)
                a,b,c = (pts[i] for i in face[:3])
                p = a.lerp(b,rng.uniform(.08,.81)).lerp(c,rng.uniform(.15,.67))
                v = (p-mid).normalized()
                side = v.cross(Z).normalized()
                p -= v*.05
                d = rng.uniform(.16,.32)
                q = p+v*d*.5
                mesh([p,q-side*d*.39,p+v*d-Z*.055,q+side*d*.39,q+Z*.035],
                     [(0,1,4),(4,1,2),(4,2,3),(4,3,0)],(rng.choice(palette[1:]),19))

    for key,rows in sorted(groups.items()):
        tag = '%+03d %+03d'%key
        section('05 Garden | Yodo outer '+tag,1150,True)
        crowns.clear()
        tips = []
        for row in rows:
            start = len(crowns)
            saved = tree(row)
            tips.append((saved,crowns[start:]))
        section('05 Garden | Yodo leaves '+tag,82,True)
        for saved,cluster in tips:
            details(saved,cluster)
    crowns.clear()
    print('KYOTO_GROVES',sum(map(len,groups.values())),len(groups),'exterior tiles')
