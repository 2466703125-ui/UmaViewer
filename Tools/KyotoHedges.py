"""Kyoto planting. Load through KyotoBlender after KyotoHedgesSurvey.py.
Coordinates are metres in Blender (viewer X, viewer Z, elevation). Only the
visible, closed, permanent shells enter the physics stream. Low and Tall are
separate meshes because the two profiles use different jump tests.
"""
from collections import defaultdict


# From self-shaded skirt through the spring tips. Colours are sRGB, shared
# across tiles so the Blender editing scene doesn't collect per-leaf materials.
_PITTOSPORUM = (0x233c27, 0x2e512d, 0x3d6531, 0x4a7636, 0x5b853a, 0x759948, 0x97b958)
_TEA = (0x233921, 0x325025, 0x426323, 0x53742e, 0x688738, 0x809d44, 0x98b653)
_LAUREL = (0x1b3b2b, 0x254e32, 0x31653a, 0x42753e, 0x528547, 0x679549, 0x87af56)
_HOLLY = (0x233c24, 0x2b4f29, 0x36642e, 0x467532, 0x538339, 0x6c9443, 0x88b354)
_FLOWERS = ((0xc63231,0xe24636,0xed6e4d), (0xd2697d,0xf6a293,0xffdfc4),
            (0xde882a,0xfbc845,0xffdf75))


def _hedge_shell(row, rng):
    """Conforming inset cap over a chamfered, scalloped plan, including holes."""
    cells = row['rim']
    height = row['height']
    wall = height>4.
    palette = _HOLLY if wall else (_TEA if row['bed'] else rng.choice((_PITTOSPORUM,_TEA,_HOLLY)))
    # Relative height, fraction of the edge inset and tint. Each body ring
    # shares its vertices with its neighbours, including the hidden base cap.
    levels = ((0.,1.,0),(.052,.47,1),(.20,.14,2),(.36,.09,2),(.53,.09,3),(.68,.09,3),
              (.81,.10,3),(.893,.16,4),(.962,.53,4),(1.,1.,5)) if wall else (
             (0.,1.,0),(.137,.53,1),(.358,.09,2),(.615,.06,3),(.821,.11,3),(.934,.44,4),(1.,1.,5))
    pts, faceset, paints = [], [], []
    count = len(cells)
    for k,(rise,inset,tint) in enumerate(levels):
        for i,(x,z,a,b,y,h) in enumerate(cells):
            spread = inset
            if k and k<len(levels)-1:
                if wall:
                    # Carry the same lobes up the six-metre walls. Independent
                    # displacement at this scale makes a sawtooth in raking light.
                    spread += .075*sin(x*.8+z*.93+rise*1.8)+.055*sin(x*1.72-z*1.35+rise*2.8)
                    spread += rng.uniform(-.025,.025)
                else:
                    spread += rng.uniform(-.05,.347) + .17*sin(x*2.63-z*1.92+rise*4)
            q = y + h*rise
            if not k:
                q = y - (.157 if wall else .064)
            elif k==len(levels)-1:
                q -= rng.uniform(.001,min(.037*h,.083))
            else:
                jitter = .004 if wall else .021
                q += rng.uniform(-jitter,jitter)*h
            pts.append(V((x+(a-x)*spread,z+(b-z)*spread,q)))
        if not k:
            continue
        start = count*(k-1)
        for n in row['rings']:
            for j in range(n):
                a,b = start+j,start+(j+1)%n
                faceset.append((a,b,b+count,a+count))
                shade = tint-1 if rng.random()<.84 else tint
                paints.append((palette[shade],32))
            start += n
    offset = len(pts)-count
    for a,b,c in row['triangles']:
        faceset.extend(((c,b,a),(offset+a,offset+b,offset+c)))
        paints.extend(((palette[0],32),(palette[4+int(rng.random()<.25)],32)))
    return pts,faceset,paints,palette


def _bank_shell(row, rng):
    """The 28.7 m flagpole bank has a short raised ridge and a long battered
    back. Keep the steep wall on the flag side; close both end cheeks."""
    # Local directions come from the longest measured edge of the cap.
    rim = [V((x,z,0)) for x,z,*_ in row['rim']]
    # Average the long edge directions (the bank isn't aligned to the path).
    base = V((0.,0.,0.))
    for x,z in zip(rim[1:]+rim[:1],rim):
        d = x-z
        if abs(d.x)>4*abs(d.y):
            base += d if d.x>0 else -d
    u = base.normalized()
    v = Z.cross(u)
    along = [p.dot(u) for p in rim]
    depth = [p.dot(v) for p in rim]
    origin = u*min(along)+v*min(depth)+Z*row['rim'][0][4]
    length, width = max(along)-min(along),max(depth)-min(depth)
    assert 28.4<length<29. and 3.5<width<3.9, (length,width)
    palette = _PITTOSPORUM
    cross = ((.055,-.073,0),(.959,-.073,0),(.994,.018,1),(.927,.166,2),(.667,.82,3),
             (.350,1.60,4),(.25,1.855,5),(.076,1.804,5),(.014,1.694,4),
             (.005,1.125,3),(.003,.503,2),(.020,.196,1))
    count = len(cross)
    parts = ceil(length/.545)
    pts, faceset, paints = [], [], []
    for j in range(parts+1):
        for k,(offset,h,tint) in enumerate(cross):
            cheek = (.093 if k in (0,1,6,7,8) else .012)
            s = cheek if j==0 else length-cheek if j==parts else j*length/parts
            pt = origin+u*s+v*(offset*width+rng.uniform(-.019,.019))+Z*(h+rng.uniform(-.024,.017))
            if 2<=k<=6:
                # Measured base01 ridge and grade. The retained URA KYOTO
                # lettering in alpha[148:166] clears this plane by 22-53 mm.
                across = (pt.x+44.12389)*.158381+(pt.y-40.12124)*.987378
                pt.z = 1.9047-.674*across
            pts.append(pt)
        if j:
            start = (j-1)*count
            for k,(_,_,shade) in enumerate(cross):
                i,ii = start+k,start+(k+1)%count
                faceset.append((i,ii,ii+count,i+count))
                paints.append((palette[shade],32))
    for j,sign in ((0,-1),(parts,1)):
        centre = len(pts)
        pts.append(origin+u*(j*length/parts)+v*(.40*width)+Z*.633)
        for k in range(count):
            a,b = j*count+k,j*count+(k+1)%count
            faceset.append((a,b,centre) if sign>0 else (b,a,centre))
            paints.append((palette[2+int(cross[k][1]>1.)],32))
    return pts,faceset,paints,palette


def _mound_shell(plant,rng):
    code,x,z,y,a,b,height,angle = plant
    card = code.startswith('grass')
    palette = rng.choice((_LAUREL,_LAUREL,_PITTOSPORUM)) if card else rng.choice((_TEA,_HOLLY))
    u = V((cos(angle),sin(angle),0.))
    v = Z.cross(u)
    centre = V((x,z,y))
    n = 17 if card else 15
    phase,front,topwave = [rng.uniform(0.,2*pi) for _ in range(3)]
    pts, faceset, paints = [], [], []
    lean = (u*rng.uniform(-.102,.102)+v*rng.uniform(-.075,.075))*height
    # Rounded shoulders and off-centre tips. Low-frequency lobes propagate
    # from one band to the next, with a small twist toward the growing tips.
    levels = ((0.,.561,0),(.111,.773,1),(.258,.935,1),(.454,.991,2),
              (.643,.925,3),(.814,.747,3),(.940,.426,4))
    for k,(h,w,tint) in enumerate(levels):
        for j in range(n):
            q = phase+2*pi*(j+rng.uniform(-.103,.103)+h*.481)/n
            swell = .058*sin(q*3+front+h*2.2)+.041*sin(5*q+topwave-h*2.6)+.019*cos(7*q+phase)
            broad = w*(.998+swell+rng.uniform(-.017,.017))
            lift = .027*sin(3*q+topwave+h)+.018*cos(4*q-front+h*2.)+rng.uniform(-.016,.016)
            rise = min(.987,h+lift)*height if k else -.081
            pts.append(centre+(u*(a*cos(q))+v*(b*sin(q)))*broad+Z*rise+lean*h*h)
        if not k:
            continue
        for j in range(n):
            i,ii = (k-1)*n+j,(k-1)*n+(j+1)%n
            faceset.append((i,ii,ii+n,i+n))
            paints.append((palette[tint-1+int(rng.random()<.41)],32))
    start = len(pts)-n
    top = len(pts)
    pts.extend((centre+Z*height+lean,centre-Z*.083))
    for j in range(n):
        k = (j+1)%n
        faceset.extend(((start+j,start+k,top),(k,j,top+1)))
        paints.extend(((palette[4+int(rng.random()<.21)],32),(palette[0],32)))
    return pts,faceset,paints,palette


def _sprouts(record, rng, geo, tips, stems, buds):
    """Use the actual shell faces as the attachment sites. A branch starts
    slightly below ground. Its forks disappear into the body of the hedge."""
    pts, faceset, paints, palette = geo
    mound = isinstance(record,list)
    height = record[6] if mound else record['height']
    bed = 0 if mound else record['bed']
    tall = height>4
    bank = not mound and record['code']=='1-3780'
    # Leave room for the player to clear even the tallest jumpable shrub.
    # Fold new growth near the crown, without changing the physical shell.
    crown = None
    if height<=1.28:
        crown = max(pt.z for pt in pts)+min(.047,1.277-height)
    for panel,(f,paint) in enumerate(zip(faceset,paints)):
        # Preserve the trimmed, lettered side without pruning the flag side,
        # the crest or the two closed cheeks of the bank.
        if bank and len(f)==4 and 2<=panel%12<=5:
            continue
        a,b,c = (pts[j] for j in f[:3])
        normal = (b-a).cross(c-a)
        # Weight the two triangles by their actual area. Outer bevels are
        # asymmetric; a 50:50 choice piles leaves onto the narrow triangles.
        first = area = normal.length*.5
        if len(f)>3:
            second = (c-a).cross(pts[f[3]]-a)
            area += .5*second.length
        if area<.00001 or normal.z<-.55*normal.length:
            continue
        normal.normalize()
        # Vary the amount of fine geometry with the scale of the planting.
        # Long distant belts rely on the world-space shader for leaf grain.
        if mound:
            density = 15.1 + min(15.,1.33/(record[4]*record[5]))
        elif bed:
            density = 2.95
        elif tall:
            # Concentrate shoots along the shoulder and at eye height on
            # the course face; give fewer to wide, nearly horizontal caps.
            density = 1.04
            if normal.z>.16 or paint[0] in palette[1:3]:
                density *= 1.31
        else:
            density = 8.35 if height<1.3 else 3.79
            if record['code'] in ('4-168','4-184','1-3780'):
                density *= 1.66
        if normal.z>.66 and tall:
            density *= .17
        if tall and normal.z<.35 and normal.dot(V((-a.x,-a.y,0.)))<0.:
            density *= .29
        shade = palette.index(paint[0])
        amount = int(rng.random()+area*density)
        for _ in range(amount):
            # Barycentric point on a real face triangle, not a bounding box.
            if len(f)==3 or rng.random()*area<first:
                p,q,r,n = a,b,c,normal
            else:
                p,q,r,n = a,c,pts[f[3]],second.normalized()
            u,v = rng.random(),rng.random()
            if u+v>1:
                u,v = 1.-u,1.-v
            root = p+(q-p)*u+(r-p)*v
            span = rng.uniform(.082,.137) * (.977 if mound else 1.23 if tall else .982)
            if height<.68:
                span *= .76
            # Never grow through the lettering at the edge of the bank.
            if bank:
                across = (root.x+44.12389)*.158381+(root.y-40.12124)*.987378
                if root.z>1.9047-.674*across-span*1.55 and across>-.15:
                    continue
            tips.append((root,n,span,palette,shade,rng.random()*2*pi,crown))
        if bed and normal.z>.66:
            for _ in range(int(area*9.2+rng.random())):
                u,v = rng.random(),rng.random()
                if u+v>1:
                    u,v = 1.-u,1.-v
                buds.append((a+(b-a)*u+(c-a)*v,bed))
        if len(f)==4 and shade==0 and abs(normal.z)<.55 and rng.random()<(.080 if mound else .145):
            stems.append((a,b,normal))


def _leaf_axes(n,phase):
    axis = n.cross(Z)
    if axis.length<.04:
        axis = V((1.,0.,0.))
    axis.normalize()
    return axis*cos(phase)+n.cross(axis)*sin(phase)


def _clip_tip(p,crown):
    if crown is None or p.z<=crown-.052:
        return p
    # Saturating bend with a continuous tangent at the transition.
    excess = p.z-(crown-.052)
    return V((p.x,p.y,crown-.052*.052/(.052+excess)))


def _blade(base,n,phase,size,shade,palette,rng,reach,young,crown):
    """Two facets sharing one raised midrib. Skew, roll and taper vary
    between a broad mature leaf and a smaller emerging tip."""
    side = _leaf_axes(n,phase)
    across = n.cross(side)
    length = size*rng.uniform(.80,1.10)
    # Keep a distinct shoulder for each species, and curl the tip on
    # overwintered foliage without increasing the collision envelope.
    broad = palette in (_PITTOSPORUM,_LAUREL)
    shoulder = (.61 if broad else .465)+rng.uniform(-.081,.081)
    width = length*rng.uniform(.276,.384)*(.86 if young else 1.0)
    tilt = rng.uniform(-.33,.33)
    ray = (side*.904+n*reach+Z*rng.uniform(.025,.286)).normalized()*length
    mid = base + ray*shoulder+n*length*rng.uniform(.04,.126)
    tip = base + ray + across*width*rng.uniform(-.37,.37)
    wing = (across+n*tilt)*width
    fold = n*width*rng.uniform(.18,.43)
    tint = min(6,shade+rng.choice((1,1,2,2,3) if young else (0,1,1,2)))
    leaf = [base,mid-wing-fold,tip,mid+wing*.93-fold]
    mesh([_clip_tip(v,crown) for v in leaf],
         [(0,1,2),(0,2,3)],
         [(palette[tint],33),(palette[max(0,tint-1)],33)])


def _lobes(sites,rng):
    # The second tier grows through the angular gaps of this first pair.
    for p,n,size,palette,shade,phase,crown in sites:
        base = p-n*(size*.126)
        _blade(base,n,phase,size,shade,palette,rng,rng.uniform(.37,.64),False,crown)
        _blade(base,n,phase+rng.uniform(2.55,3.13),size,shade,palette,rng,
               rng.uniform(.34,.59),False,crown)


def _sprig(sites,rng):
    # Offset leaf axils along a tapered young stem. A small proportion
    # of longer shoots emerge above the trimmed, denser understory.
    for p,n,size,palette,shade,phase,crown in sites:
        phi = phase+rng.uniform(1.04,1.75)
        root = p-n*(size*.12)
        first = last = root
        if rng.random()<.147:
            side = _leaf_axes(n,phi+.91)
            rise = (side*.26+n*.39+Z*.38)*size
            first = root+rise*.55
            last = first+(rise*.66+Z*(size*.129))*.68
            w = n.cross(side)*size*.022
            stem = [root-w,root+w,first-w*.71,first+w*.71,last]
            mesh([_clip_tip(v,crown) for v in stem],
                 [(0,1,3,2),(2,3,4)],(0x806444,34))
        _blade(first,n,phi,size*.93,shade,palette,rng,rng.uniform(.48,.77),True,crown)
        _blade(last,n,phi+rng.uniform(2.52,3.25),size*.86,shade,palette,rng,
               rng.uniform(.49,.79),True,crown)


def _twigs(stems,rng):
    # Roots start below the soil. A tapered triangular elbow and two
    # oblique forks return inside the skirt instead of projecting stubs.
    for a,b,n in stems:
        side = (b-a).normalized()
        out = V((n.x,n.y,0.)).normalized()
        start = a.lerp(b,rng.uniform(.18,.82))+out*.026
        joint = start+Z*rng.uniform(.111,.17)+out*.028
        branch = [start+side*.018,start-side*.018,start+out*.023,
                  joint+side*.013,joint-side*.013,joint+out*.015]
        branch.extend(joint+side*offset+Z*rng.uniform(.088,.152)-out*.108
                      for offset in (-.069,.094))
        mesh(branch,[(0,1,4,3),(1,2,5,4),(2,0,3,5),
                     (3,4,6),(4,5,6),(5,3,6),(3,4,7),(4,5,7),(5,3,7)],(0x584433,34))


def _blooms(sites,rng):
    for p,bed in sites:
        color = _FLOWERS[bed-1]
        radius = rng.uniform(.031,.067)
        head = p+Z*(radius*.88)
        start = rng.random()*2*pi
        crown = [head+V((cos(t),sin(t),rng.uniform(-.14,.39)))*radius
                 for t in (start+2*pi*j/5 for j in range(5))]
        mesh([p-Z*.014,*crown,head+Z*(radius*.181)],
             [f for j in range(5) for f in ((0,(j+1)%5+1,j+1),(j+1,(j+1)%5+1,6))],
             [(color[rng.choice((0,1)) if j%2==0 else rng.choice((1,1,2))],0) for j in range(10)])


def build_kyoto_hedges(qa):
    global frame
    original = frame
    data = json.loads((qa/'Hedges'/'site.json').read_text(encoding='utf8'))
    cells = defaultdict(list)
    for item in data['rows']+data['plants']:
        if isinstance(item,list):
            x,z = item[1:3]
        else:
            x,z = np.mean(np.asarray(item['rim'])[:,:2],axis=0)
        cells[(math.floor(x/82),math.floor(z/82))].append(item)
    try:
        for (x,z),items in sorted(cells.items()):
            label = '%+03d %+03d'%(x,z)
            leaves,branches,flowers = [],[],[]
            def layer(kind,limit=0):
                section('08 Hedge | '+kind+' '+label,limit,True)
            for low in (True,False):
                group = []
                for record in items:
                    height = record[6] if isinstance(record,list) else record['height']
                    if (height<=1.28)==low:
                        group.append(record)
                if not group:
                    continue
                layer('Low' if low else 'Tall')
                for record in group:
                    name = record[0] if isinstance(record,list) else record['code']
                    local = random.Random('Yodo autumn '+name)
                    if isinstance(record,list):
                        geom = _mound_shell(record,local)
                    elif name=='1-3780':
                        geom = _bank_shell(record,local)
                    else:
                        geom = _hedge_shell(record,local)
                    mesh(*geom[:3],2)
                    _sprouts(record,local,geom,leaves,branches,flowers)
            if leaves:
                layer('Leaf',106)
                _lobes(leaves,random.Random('Canopy '+label))
                _blooms(flowers,random.Random('Blooms '+label))
                layer('Sprig',42)
                _sprig(leaves,random.Random('Blade '+label))
                _twigs(branches,random.Random('Roots '+label))
    finally:
        frame = original
    print('KYOTO_HEDGES',len(cells),'tiles',len(data['rows']),'beds and hedges',
          len(data['plants']),'shrubs',flush=True)


if __name__=='__main__':
    # Optional isolated Blender roundtrip. Keep QA under Hedges/ only.
    import bpy, sys, random, json, math
    from pathlib import Path
    path = Path(__file__).with_name('HanshinBlender.py')
    root = Path(sys.argv[sys.argv.index('--')+1])
    folder = root/'Hedges'
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.context.scene.unit_settings.system = 'METRIC'
    __name__ = 'yodo_authoring'
    exec(compile(path.read_text(encoding='utf-8-sig'),str(path),'exec'),globals())
    U,N = 1.,0.
    binary = folder/'Hedges.bytes'
    build_kyoto_hedges(root)
    flush()
    bpy.ops.wm.save_as_mainfile(filepath=str(folder/'Hedges.blend'),compress=True)
    bpy.ops.wm.open_mainfile(filepath=str(folder/'Hedges.blend'))
    bpy.context.view_layer.update()
    export()
