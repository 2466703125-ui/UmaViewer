"""Context model for high-level views. Derived from GSI DEM and OSM footprints.
Building heights beyond the course are approximations unless tagged by OSM.
"""
def build_context(qa):
    data=json.loads((qa/'Geodata'/'district.json').read_text(encoding='utf8'))
    arch=np.load(qa/'Geodata'/'land.npz')
    pts=arch['v'];faces=arch['faces'];border=arch['sd']
    rng.seed(13006)
    # Keep the surveyed campus and the authored podium clear of the outer infill.
    # Consistent counter-clockwise winding before conversion to Y-up.
    for idx,start in enumerate(range(0,len(faces),110000)):
        section('09 Context | Musashino ground %02d'%idx,0,True)
        part=faces[start:start+110000];used,f=np.unique(part,return_inverse=True)
        f=f.reshape(-1,3)
        q=pts[part].mean(1)
        d=np.hypot(q[:,0],q[:,1])
        h=q[:,2]
        grade=np.where(d<1480,0,np.where(h>12,2,np.where(h< -6,3,1)))
        cols=[(0x87897a,31),(0x8b9785,31),(0x536c51,31),(0x567052,31)]
        flags=(d<1990).astype(int)
        mesh(pts[used].tolist(),f.tolist(),[cols[i] for i in grade],flags.tolist())
    # Actual plan footprints outside a clearance buffer of the public course.
    any_access=any(o.name.startswith('11 Access |') for o in bpy.context.scene.objects)
    groups={}
    for row in data['buildings']:
        fid,shape,y,h=row
        # Replaced by the walked gate halls, station masses and bridge roofs.
        # Suppress the original map proxies only when authoring the connections.
        if any_access and fid in (172050707,172050708,172050710,172407313,399609659,570024402,1428352607):
            continue
        sx,sz=shape[0];key=(int(sx//433),int(sz//433))
        groups.setdefault(key,[]).append(row)
    for key,items in groups.items():
        section('09 Context | Fuchu %s %s'%key,0,True)
        for fid,shape,y,h in items:
            size=max(math.dist(a,shape[0]) for a in shape)
            walls=(rng.choice([0xcec6b8,0xafa399,0x9a9593,0x9a9286,0xbdbbb1,0xb6aba1,0xcccbc1,0xc8c7bb,0xd7d6cb,0xbab2a3]),30)
            colour=(rng.choice([0x53606b,0x5c5d59,0x4f5657,0x815c50,0x788079,0x707777]),3)
            polygon(shape,y-min(6,1.4+size*.023),y+h,colour,2,walls)
            if size>36:
                x=sum(p[0] for p in shape)/len(shape);z=sum(p[1] for p in shape)/len(shape)
                # Low roof services only on convex footprints.
                cross=[(b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0]) for a,b,c in zip(shape,shape[1:]+shape[:1],shape[2:]+shape[:2])]
                if min(cross)*max(cross)>=0:
                    box(x,z,y+h+.575,3.28,3.17,1.16,steel)
    # Street strips are aligned to the registered ways, with rail ballast
    # and paired steel tracks visibly distinct from asphalt.
    section('09 Context | Streets and rail corridors',0,True)
    for tag,line in data['streets']:
        rail=tag=='rail';width={'rail':2.4,'trunk':12.,'primary':10.,'secondary':8.,'tertiary':6.7}.get(tag,4.45)
        for a,b in zip(line,line[1:]):
            if math.dist(a,b)<.2:continue
            x,z,h=a;u,n,t=b
            l=math.hypot(x-u,z-n)
            if l<.15:continue
            ax=(n-z)/l;az=(x-u)/l
            def lane(center,w,dy,col):
                def c(a,d):return (a[0]+ax*d,a[1]+az*d,a[2]+dy)
                mesh([c(a,center+w*.5),c(b,center+w*.5),c(b,center-w*.5),c(a,center-w*.5)],[(0,1,2,3)],col)
            lane(0,width,.082,(0x625953 if rail else 0x66696b,7))
            if rail:
                for k in [-1,1]:lane(.64*k,.087,.133,steel)
            if width>6:lane(0,.11,.112,(0xd3ca9c,0))
    for p in data['water']:
        if len(p)>=3:polygon(p,-8,-3.5,(0x426a69,17))
    # Ground planes in the city are intentionally not navigational routes.
    scene=bpy.context.scene
    scene['Geodata']='© OpenStreetMap contributors, ODbL. https://www.openstreetmap.org/copyright. Processed Geospatial Information Authority of Japan elevation tiles. See Geodata/NOTICE.txt.'
