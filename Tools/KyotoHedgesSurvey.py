"""Measure local Kyoto planting from the 10008 survey. Run with python -B
Tools/KyotoHedgesSurvey.py QA_DIR. No atlas samples or source triangles are
exported. The old-beams cut list uses the original zero-based triangle IDs.
"""
import csv
import json
import sys
from pathlib import Path

import numpy as np
import shapely as sh
from TokyoParkSurvey import groups, read_mesh, Surface, table


def waypoints(folder):
    # Include the end-on view that exposed the paper shrubs, both banks of the
    # sloped hedge and the junction of the two differently trimmed low hedges.
    table(folder, 'shots.csv', 'name,ex,ey,ez,tx,ty,tz,fov', [
        ('HedgeFlagpole', -34.08, 1.87, 33.55, -29.77, .89, 33.91, 50),
        ('HedgeFlagpoleRear', -25.93, 2.46, 35.01, -32.8, .88, 33.84, 47),
        ('HedgeGateEnd', -13.15, 2.15, 33.44, -17.90, 1.06, 35.94, 53),
        ('HedgeGateRear', -35.24, 2.35, 35.22, -28.83, 1.05, 37.38, 52),
        ('HedgeGateSlope', -11.92, 2.80, 42.30, -22.67, 1.15, 38.26, 49),
        ('HedgeThird', 15.8, 2.00, 40.41, 22.1, .79, 43.60, 51),
        ('HedgeThirdJoin', 24.77, 1.41, 40.71, 26.34, .77, 42.80, 48),
        ('HedgeThirdRear', 34.20, 1.88, 45.73, 30.61, .98, 42.15, 48),
        ('HedgeHorseTurn', 24.12, 2.23, 39.72, 32.14, 1.27, 37.82, 54),
        ('HedgeLowMound', -81.31, 1.21, 82.30, -78.59, .40, 82.62, 41),
        ('HedgeWest', -536.69, 1.66, 110.63, -538.08, 1.64, 126.52, 59),
        ('HedgeOuter', -543.20, 2.01, 61.41, -548.10, 2.65, 70.2, 56),
        ('HedgeEast', 247.76, 1.88, -32.74, 251.74, 1.32, -27.07, 47),
    ])
    table(folder, 'jumps.csv', 'id,x,y,z,dx,dz,height,depth,width,role', [
        ('ThirdLow', 19.811, 0., 43.909, .14831, .98894, 1.02116, .564, 12.93, 'jump'),
        ('ThirdMid', 32.797, 0., 41.799, .14831, .98894, 1.18059, 1.175, 13.39, 'jump'),
        ('Mound', -78.586, 0., 82.619, .98894, -.14831, .687, 1.14, 1.19, 'jump'),
        ('EastWall', 251.831, 0., -29.27, .997, .075, 3.07, 1.74, 42., 'tall'),
        ('HorseWall', 32.257, .04997, 36.98, -.1547, -.98796, 2.08, .954, 38.4, 'tall'),
    ])


def polygon_of(t):
    # Dissolve the projected crown, discarding only sub-centimetre UV seam
    # slivers. Four formal knot gardens have real through-openings in plan.
    faces = sh.polygons(t[:, :, :2])
    merged = sh.union_all(faces[sh.area(faces) > 1.e-7], grid_size=.001)
    parts = [p for p in sh.get_parts(merged) if p.area > .02]
    assert len(parts) == 1, [p.area for p in parts]
    poly = parts[0]
    holes = [h for h in poly.interiors if sh.Polygon(h).area > .02]
    poly = sh.Polygon(poly.exterior, holes)
    poly = poly.buffer(.025, join_style='mitre').buffer(-.05, join_style='mitre').buffer(.025, join_style='mitre')
    return sh.orient_polygons(sh.simplify(poly, .028))


def profile(poly, step, inset):
    # Trim the sharpest corners first. Both cap rings share the inset
    # triangulation. Material panels are lofted out to the surveyed perimeter.
    rings = []
    for contour in [poly.exterior, *poly.interiors]:
        p = sh.get_coordinates(contour)[:-1]
        segments = np.roll(p, -1, 0) - p
        length = np.linalg.norm(segments, axis=1)
        direction = segments / length[:, None]
        corner = np.minimum(inset * 1.44, np.minimum(length, np.roll(length, 1)) * .22)
        q = []
        for a, b, c, d in zip(p, corner, np.roll(direction, 1, 0), direction):
            q.extend([a-b*c, a+b*d])
        line = sh.segmentize(sh.LinearRing(q), step)
        p = sh.get_coordinates(line)[:-1]
        v = np.roll(p, -1, 0) - p
        size = np.linalg.norm(v, axis=1)
        v = v / size[:, None]
        normal = v[:, ::-1] * (1., -1.)
        normal += np.roll(normal, 1, 0)
        normal /= np.maximum(np.linalg.norm(normal, axis=1)[:, None], .1)
        limit = np.minimum(inset, np.minimum(size, np.roll(size, 1))*.65)
        rings.append((p, normal * limit[:, None]))
    for factor in (1., .75, .50, .25, .1):
        loops = [p-factor*n for p,n in rings]
        cap = sh.Polygon(loops[0],loops[1:])
        if cap.is_valid and cap.minimum_clearance > .00025:
            break
    else:
        raise ValueError('invalid inset ' + str(poly.bounds))
    points = np.concatenate(loops)
    indices = {tuple(p): i for i,p in enumerate(points)}
    facets = sh.get_parts(sh.constrained_delaunay_triangles(cap))
    face = sh.get_coordinates(sh.orient_polygons(facets)).reshape(-1,4,2)[:,:3]
    tri = [[indices[tuple(p)] for p in t] for t in face]
    assert len(tri) == len(points) - 2 + 2 * len(cap.interiors)
    return np.concatenate([p for p, _ in rings]), points, list(map(len,loops)), tri


def hedge_record(code, poly, p, terrain, bed):
    wall = np.ptp(p[:, 2]) > 5.9
    level = p[:, 2].min()
    top = p[:, 2].max()
    # Fit the lower rim only. Do not project the planted edges down through
    # the two service ramps, which are up to four metres below their coping.
    near = p[p[:, 2] < level + (1.65 if wall else .25)]
    if code in ('2-4736','2-4945'):
        near = p[p[:, 2] < top - .28]
    if wall:
        height = 6.
    elif bed:
        height = .507 if bed==1 else .363
    else:
        height = {'1-3780':1.855,'2-4736':.41,'2-4945':.899,
                  '2-4901':1.79,'4-1321':2.08,'4-1345':2.08}.get(code,top-max(0.,level))
    step = 1.50 if wall else (.48 if height < 1.31 else .77)
    inset = .30 if wall else min(.126, height*.091)
    rim, cap, rings, tri = profile(poly, step, inset)
    order = np.linalg.norm(rim[:, None, :] - near[None, :, :2], axis=2)
    fallback = near[order.argmin(axis=1), 2]
    if code=='1-3962':
        fallback[:] = 0.
    ground = np.array([terrain.elevation(v) for v in rim], dtype=float)
    missing = ~np.isfinite(ground)
    if code not in ('2-4736','2-4945'):
        missing |= abs(ground-fallback)>.34
    ground[missing] = fallback[missing]
    floor = np.full(len(rim),height)
    if wall:
        high = np.unique(p[p[:, 2] > level+5.2],axis=0)
        # Interpolate the measured peaks. Suppress bevel vertices at the
        # eaves by weighting nearby higher points more heavily.
        d = np.linalg.norm(rim[:,None,:]-high[None,:,:2],axis=2)
        floor = np.clip(np.max(high[None,:,2]-d*.044,axis=1)-ground,5.66,6.25)
    return dict(code=code, bed=bed, height=round(height,5), rings=rings, triangles=tri,
                missing=int(missing.sum()), rim=np.column_stack((rim,cap,ground,floor)).round(6).tolist())


def fixtures(qa, raw, land):
    removed, designs, polygons, spheres = [], [], [], []
    for digit,count in enumerate((17657,8853,5236,7111),1):
        name = 'base0'+str(digit)
        t = read_mesh(raw,name)
        assert len(t)==count, (name,len(t))
        uv = t[:,:,3:]
        # The hedge, boundary belt and floral UV islands are distinct.
        # Exclude the surveyed hurdle packs and obsolete podium plantings.
        lo, hi = uv.min(1), uv.max(1)
        def island(a,b,c,d):
            return (lo[:,0]>=a)&(lo[:,1]>=b)&(hi[:,0]<=c)&(hi[:,1]<=d)
        hedge = island(.415,.167,.811,.216) | island(.001,.35,.278,.500)
        if digit == 1:
            hedge[3780:3794] = True  # bank at the flagpoles, different crown UV
        if digit == 2:
            hedge[4736:4831] = True  # includes the planted flared end
        if digit == 4:
            for first,last in ((1415,1547),(1677,1686),(5862,5964)):
                hedge[first:last+1] = False  # whole components inside converted stand
        with (qa/'Park'/'old-beams.csv').open(encoding='utf-8-sig') as f:
            for r in csv.DictReader(f):
                if r['mesh'] == name:
                    hedge[int(r['from']):int(r['inclusiveEnd'])+1] = False
        cut = hedge.copy()
        objects = []
        for ix, p, c, e in groups(t):
            uvmin = uv[ix].min((0,1))
            uvmax = uv[ix].max((0,1))
            if len(ix)==30 and np.allclose([*uvmin,*uvmax],[.399,.629,.482,.763],atol=.001):
                spheres.append(('%d-%d'%(digit,min(ix)),*c[:2],*e[:2],p[:,2].max(),e[2]))
                cut[ix] = True
            if ((len(ix)==38 and .51<e[2]<.53 and abs(uvmin[0]-.867)<.001) or
                (len(ix)==22 and .36<e[2]<.38 and min(abs(uvmin[0]-a) for a in (.869,.414))<.001)):
                bed = 1 if len(ix)==38 else (2 if uvmin[0]>.8 else 3)
                objects.append((ix,p,bed))
                cut[ix] = True
        ids = np.flatnonzero(hedge)
        objects.extend((ids[ix],p,0) for ix,p,_,_ in groups(t[ids]))
        for ix,p,bed in sorted(objects,key=lambda item:item[0].min()):
            code = '%d-%d'%(digit,min(ix))
            poly = polygon_of(t[ix])
            designs.append(hedge_record(code,poly,p,land,bed))
            polygons.append(poly)
        spans = np.flatnonzero(np.diff(np.r_[False,cut,False])).reshape(-1,2)
        removed.extend((name,int(a),int(b)-1) for a,b in spans)
    counts = [sum(d['bed']==k for d in designs) for k in range(4)]
    assert counts == [53,20,4,4] and len(spheres)==265, (counts,len(spheres))
    return designs,polygons,sorted(spheres),removed


def road_of(qa):
    with (qa/'Park'/'routes.csv').open(encoding='utf-8-sig') as f:
        path = [(float(r['x']),float(r['z'])) for r in csv.DictReader(f) if r['run']=='InfieldLoop']
    return sh.LineString(path)


def register_plants(qa,raw,land,polygons,spheres):
    road = road_of(qa)
    park = json.loads((qa/'Park'/'site.json').read_text(encoding='utf-8'))
    avoid = polygons + [sh.LineString(r) for r in park['lake']['rails']]
    avoid.append(sh.Polygon(park['lake']['shore']))
    # Fixed rail mesh and working lanes are both checked in plan.
    for i in range(1,9):
        for suffix in ('','_H'):
            t = read_mesh(raw,'fence0'+str(i)+suffix)
            avoid.extend(sh.linestrings(np.concatenate((t[:,:,:2],t[:,:1,:2]),axis=1)))
    tree = sh.STRtree(avoid)
    output = []
    records = []
    for code,x,z,w,d,peak,extent in spheres:
        h = land.elevation((x,z))
        assert h is not None
        height = np.clip(peak-h,.76*extent,1.08*extent)
        output.append([code,x,z,h,w*.496,d*.496,height,0.])
        records.append((code,'round',x,z,x,z,h,w,d,height,0.))
    cards = sorted(raw.glob('grass*-triangles.csv'))
    assert len(cards)==288
    reserved = []
    for file in cards:
        name = file.name.split('-')[0]
        p = read_mesh(raw,name)[:,:,:3].reshape(-1,3)
        w,d,extent = np.ptp(p,axis=0)
        assert d<.0002 and len(p)==6
        x,z = origin = (p.max(0)[:2]+p.min(0)[:2])*.5
        u,n = .98836151*x-.15212339*z,.15212339*x+.98836151*z
        if -357.<u<87. and n>=164.5:
            reserved.append(name)
            records.append((name,'podium',x,z,'','','','','','',''))
            continue
        a,b = .366*w,.247*w
        height = min(extent*.864,1.257) if extent<1.6 else extent*.867
        # Close to the old inspection route, turn the long axis parallel to
        # the shoulder and move just far enough to keep the centreline clear.
        s = road.project(sh.Point(origin))
        pt = lambda d: np.array(road.interpolate(max(0.,s+d)).coords[0])
        tangent = pt(.2)-pt(-.2)
        tangent /= np.linalg.norm(tangent)
        normal = tangent[::-1]*[-1.,1.]
        dist = (origin-pt(0.))@normal
        if abs(dist)<3.3:
            along = tangent
            candidates = [origin]
            if abs(dist)<b+.65:
                side = (1 if dist>=0 else -1)
                # Outside of the clockwise loop keeps the inside kerb clear
                # by the two underground portals.
                if name.startswith('grassFP') and name[7:].isdigit() and 101<=int(name[7:])<=116:
                    side = 1
                candidates = [pt(0.)+normal*(b+.65)*sign for sign in (side,-side)]
        else:
            along = np.array([1.,0.])
            candidates = [origin]
        best = None
        for centre in candidates:
            # A former card can be standing at right angles to a shoreline.
            # Compare both principal axes against nearby rails and the water.
            for axis in (along,along[::-1]*[-1.,1.]):
                across = axis[::-1]*[-1.,1.]
                angle = np.arange(16)*np.pi/8
                contour = sh.Polygon(centre+np.outer(np.cos(angle)*a,axis)+np.outer(np.sin(angle)*b,across))
                clearance = road.distance(contour)
                intersections = tree.query(contour,predicate='intersects')
                penalty = max(.56-clearance,0.)*30+len(intersections)*.15
                if best is None or penalty < best[0]:
                    best = penalty,centre,axis
        _,(xx,zz),axis = best
        h = land.elevation((xx,zz))
        assert h is not None, name
        yaw = np.arctan2(axis[1],axis[0])
        output.append([name,xx,zz,h,a,b,height,yaw])
        records.append((name,'card',x,z,xx,zz,h,2*a,2*b,height,float(np.hypot(x-xx,z-zz))))
    assert len(reserved)==11, reserved
    print('Old podium sites omitted',reserved)
    table(qa/'Hedges','anchors.csv','name,class,oldX,oldZ,x,z,y,diameter,depth,height,shift',records)
    return [[code,*np.round(p,6)] for code,*p in output]


def measure(qa):
    folder = qa/'Hedges'
    folder.mkdir(exist_ok=True)
    raw = qa/'Survey'
    waypoints(folder)
    land = Surface(np.concatenate([read_mesh(raw,n+'_lm0'+str(i))
                                   for n in ('base','turf','dirt') for i in (0,1)]))
    rows,polygons,spheres,removed = fixtures(qa,raw,land)
    plants = register_plants(qa,raw,land,polygons,spheres)
    road = road_of(qa)
    table(folder,'old-beams.csv','mesh,from,inclusiveEnd',removed)
    table(folder,'borders.csv','item,bed,height,area,perimeter,openings,samples,fallback,roadDistance',[
        (r['code'],r['bed'],r['height'],round(p.area,3),round(p.length,3),len(p.interiors),len(r['rim']),
         r['missing'],round(p.distance(road),4)) for r,p in zip(rows,polygons)])
    (folder/'site.json').write_text(json.dumps(dict(rows=rows,plants=plants),separators=(',',':')),encoding='utf8')
    print('Hedge/flower solids',len(rows),'plants',len(plants),'original faces replaced',sum(b-a+1 for _,a,b in removed))


def audit(qa, source):
    """Check HNG2 after the saved Blender scene has been reopened and exported.
    Paths are a static clearance check, independent of the Player jump tests.
    """
    import gzip
    import struct
    from itertools import groupby
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components

    folder = qa/'Hedges'
    mesh_rows, shells = [], []
    with gzip.open(source,'rb') as f:
        def ints(n):
            return struct.unpack('<'+'i'*n,f.read(4*n))

        assert f.read(4)==b'HNG2'
        for _ in range(ints(1)[0]):
            size, lod, nv, ni, _ = ints(5)
            name = f.read(size).decode()
            if not name.startswith('08 Hedge | '):
                f.seek(nv*28+ni*4,1)
                for layer in (1,2):
                    n,m = ints(2)
                    f.seek(n*12+m*4,1)
                continue
            v = np.frombuffer(f.read(28*nv),'<f4').reshape(-1,7)
            i = np.frombuffer(f.read(4*ni),'<i4').reshape(-1,3)
            assert np.isfinite(v[:,:6]).all() and 0<=i.min()<=i.max()<nv
            a,b,c = v[i,:3].transpose(1,0,2)
            area = np.linalg.norm(np.cross(b-a,c-a),axis=1)*.5
            assert area.min()>1.e-9, name
            assert ints(2)==(0,0), name
            n,m = ints(2)
            p = np.frombuffer(f.read(n*12),'<f4').reshape(-1,3)
            q = np.frombuffer(f.read(m*4),'<i4').reshape(-1,3)
            count, volume = 0,0
            if lod:
                assert n==0 and m==0 and lod in (42,106)
            else:
                assert name.startswith(('08 Hedge | Low ','08 Hedge | Tall '))
                # Same positions, triangles and winding in drawing and physics.
                assert m==ni and np.array_equal(v[i,:3],p[q]), name
                edges = np.concatenate([q[:,[j,(j+1)%3]] for j in range(3)])
                matrix = coo_matrix((np.ones(len(edges)),edges.T),shape=(n,n)).tocsr()
                assert matrix.max()==1 and (matrix!=matrix.T).nnz==0, name
                count,comp = connected_components(matrix,directed=False)
                a,b,c = p[q].astype('f8').transpose(1,0,2)
                volumes = np.bincount(comp[q[:,0]],weights=np.einsum('ij,ij->i',a,np.cross(b,c))/6)
                assert volumes.min()>0., name
                volume = round(volumes.min(),5)
                shells.append(p[q][:,:,[0,2,1]])
            mesh_rows.append((name,lod,nv,len(i),n,len(q),count,volume,area.min()))
        assert not f.read(1)
    table(folder,'mesh-check.csv','mesh,lod,splitVerts,triangles,vertices,solid,closedBodies,minVolume,minArea',mesh_rows)
    assert sum(r[6] for r in mesh_rows)==623
    print('HNG2',len(mesh_rows),'meshes',sum(r[3] for r in mesh_rows),'triangles',
          sum(r[5] for r in mesh_rows),'physics triangles',sum(r[6] for r in mesh_rows),'closed bodies')

    tri = np.vstack(shells)
    shape = sh.polygons(tri[:,:,:2])
    index = sh.STRtree(shape)
    paths = []
    for area in ('Horse','Park','Track','Stand','Gate','Plaza','Apron'):
        path = qa/area/'routes.csv'
        if not path.exists():
            continue
        with path.open(encoding='utf-8-sig') as f:
            for run, rows in groupby(csv.DictReader(f),lambda r:r['run']):
                p = np.array([[float(r[k]) for k in 'xzy'] for r in rows])
                if len(p)<2:
                    continue
                hits = samples = 0
                line = sh.LineString(p[:,:2])
                distance = shape[index.nearest(line)].distance(line)
                for a,b in zip(p,p[1:]):
                    count = int(np.ceil(np.linalg.norm(b-a)/.08))+1
                    samples += count
                    segment = sh.LineString([a[:2],b[:2]])
                    if not len(index.query(segment,predicate='dwithin',distance=.40)):
                        continue
                    visits = np.linspace(a,b,count)
                    ids,j = index.query(sh.points(visits[:,:2]),predicate='dwithin',distance=.40)
                    h = tri[j,:,2] - visits[ids,2,None]
                    hits += len(np.unique(ids[(h.min(1)<1.98)&(h.max(1)>.08)]))
                paths.append((area,run,samples,round(distance,5),hits))
    table(folder,'path-check.csv','zone,run,samples,minPlanDistance,bodyHits',paths)
    print('Static path check',len(paths),'paths',sum(p[2] for p in paths),'probes',
          sum(p[-1] for p in paths),'contacts')
    assert paths and not any(row[-1] for row in paths)


if __name__ == '__main__':
    root = Path(sys.argv[1])
    if '--audit' in sys.argv:
        audit(root,Path(sys.argv[3]) if len(sys.argv)>3 else root/'Hedges'/'Hedges.bytes')
    else:
        measure(root)
