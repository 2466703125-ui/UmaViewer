"""Yodo underpasses. Run python -B Tools/KyotoCrossing.py QA_DIR before
Blender authoring. The ordered ramp rims and depths are surveyed. Pairing,
the covered alignments and architectural finishes are reconstruction.
No claim of access for visitors, horses or maintenance vehicles.
"""
from pathlib import Path
import sys
import json
import numpy as np


def kyoto_cross_survey(qa):
    from TokyoParkSurvey import read_mesh, Surface, table
    folder=qa/'Horse'
    folder.mkdir(exist_ok=True)
    raw=qa/'Survey'
    t=read_mesh(raw,'base_lm00')[:,:,:3]
    narrow=[[(734,1),(733,1)],[(731,2),(732,2)],[(731,1),(731,0)],[(703,0),(703,1)],[(704,2),(703,2)],[(705,1),(706,1)],[(707,1),(708,1)]]
    wide=[[(1087,2),(1088,2)],[(1087,1),(1087,0)],[(1089,1),(1089,2)],[(1090,1),(1089,0)],[(1092,1),(1091,0)],[(1094,1),(1093,0)],[(1096,2),(1095,2)]]
    def edges(ids):return np.array([[t[i,j]for i,j in pair] for pair in ids])
    floor=Surface(t)
    cap=read_mesh(raw,'base04')[:,:,:3]
    rows=[]
    cuts=[]
    stations=[]
    shots=[]
    spots=[]
    sections=[]
    for key,anchors,portal,culverts,ramps in [
            ('EastCut',narrow,2,(1966,1971),[733,731,None,703,705,707]),
            ('LakeCut',wide,1,(1929,1920),[1087,None,1089,1091,1093,1095])]:
        survey=edges(anchors)
        c=survey.mean(1)
        for seq,id in enumerate(culverts):
            end=survey[portal+seq]
            # Require both projected rim endpoints and the exact depth
            # before trimming any original triangle ID.
            face=cap[id:id+2].reshape(-1,3)
            for p in end:
                assert min(np.linalg.norm(face-p,axis=1))<.003,(id,p)
            assert np.max(face[:,2])<.07
            cuts.append(('base04',portal*10+seq,id,id+1))
        rings=[]
        segments=[]
        def add(edge,kind):
            if rings:segments.append(kind)
            rings.append(edge)
        def span(p,q,s):
            direction=q-p
            return p+s*direction
        add(survey[0],-1)
        for i,src in enumerate(ramps):
            a,b=survey[i],survey[i+1]
            if src is not None:
                # The existing ramps are not coplanar. Preserve their actual
                # internal diagonal, including the 5 cm crossfall at the bend.
                v=t[src:src+2]
                diagonal=0 if all(np.min(np.linalg.norm(tri-a[0],axis=1))<.001 for tri in v) else 1
                assert all(np.min(np.linalg.norm(tri-b[1-diagonal],axis=1))<.001 for tri in v)
                add(b,diagonal)
                continue
            # Interpolate the two end normals, preserving both terminal
            # rim widths. A moderate bend follows the incoming grade line.
            distance=np.linalg.norm(c[i+1]-c[i])
            controls=[]
            for edge in (a,b):
                w=edge[1]-edge[0]
                d=np.array([w[1],-w[0],0.])
                controls.append(d/np.linalg.norm(d)*distance)
            for f in np.arange(1,13)/12:
                y=(2*f**3-3*f**2+1)*c[i]+(-2*f**3+3*f**2)*c[i+1]
                y+=(f**3-2*f*f+f)*controls[0]+(f**3-f*f)*controls[1]
                offset=span(a[1]-a[0],b[1]-b[0],f)*.5
                edge=np.array([y-offset,y+offset])
                add(edge if f<1 else b,2)
        rings=np.asarray(rings)
        path=rings.mean(1)
        width=np.linalg.norm(rings[:,0]-rings[:,1],axis=1)
        length=np.linalg.norm(np.diff(path,axis=0),axis=1)
        assert min(width)>2.86 and min(length)>2.
        assert np.all(np.cross(np.diff(path,axis=0),rings[:-1,1]-rings[:-1,0])[:,2]>0)
        # Confirm the continuous uncut upper deck above the buried span.
        overhead=[]
        for i,kind in enumerate(segments):
            if kind!=2:continue
            for f in (.11,.5,.89):
                shape=span(rings[i],rings[i+1],f)
                for v in (.05,.5,.95):
                    x,z,h=span(*shape,v)
                    cover=floor.elevation([x,z])
                    assert cover is not None and cover-h>2.79,(key,x,z,h,cover)
                    overhead.append(cover-h)
        print(key,'metres',round(sum(length),3),'width',round(min(width),3),round(max(width),3),
              'headroom before lining',round(min(overhead),4),'samples',len(overhead))
        for i,edge in enumerate(rings):
            stations.append([key,i,*np.round(edge.ravel(),6),segments[i] if i<len(segments) else -1])
        sections.append(dict(key=key,rings=rings.round(7).tolist(),segments=segments))
        d=path[1]-path[0]
        d[2]=0
        d/=np.linalg.norm(d)
        start=path[0]-d*2.2
        e=path[-1]-path[-2]
        e[2]=0
        e/=np.linalg.norm(e)
        stop=path[-1]+e*1.65
        for point in (start,stop):
            sy=floor.elevation(point[:2])
            assert sy is not None and abs(point[2]-sy)<.12,(point,sy)
            point[2]=sy
        route=np.vstack([start,path,stop])
        for label,way in ((key,route),(key+'Back',route[::-1])):
            for x,z,h in way:
                rows.append((label,round(x,5),round(h+.017,5),round(z,5)))
        heading=np.degrees(np.arctan2(*d[:2]))%360
        spots.append(('东侧地道' if portal==2 else '池畔地道',
            'East underpass' if portal==2 else 'Lake underpass',
            round(start[0],5),round(start[2],5),round(start[1],5),round(heading,2)))
        for label,p,q,fov in [('Approach',start,c[1],56),('Portal',.41*c[0]+.59*c[1],path[portal+4],54),
                       ('Lining',path[portal+3],path[portal+9],58),('Exit',stop,path[-2],58)]:
            shots.append((key+label,p[0],p[2]+1.54,p[1],q[0],q[2]+1.11,q[1],fov))
    table(folder,'old-beams.csv','mesh,id,from,inclusiveEnd',sorted(cuts))
    table(folder,'routes.csv','run,x,y,z',rows)
    table(folder,'shots.csv','name,ex,ey,ez,tx,ty,tz,fov',shots)
    table(folder,'spots.csv','zh,en,x,y,z,heading',spots)
    table(folder,'sections.csv','run,n,x1,z1,y1,x2,z2,y2,diagonal',stations)
    (folder/'site.json').write_text(json.dumps(sections,indent=1),encoding='utf8')


if __name__=='__main__':kyoto_cross_survey(Path(sys.argv[1]))


def kyoto_crossing_pass(item):
    rings=[[V(p) for p in row] for row in item['rings']]
    modes=item['segments']
    key=item['key']
    east=key=='EastCut'
    deck=0. if east else .04997
    soffit=deck-(.226 if east else .328)
    asphalt=(0x726d61,16)
    washed=(0xb4b5a8,7)
    kerb=(0x989c94,7)
    grey=(0x5d6969,3)
    strip=(0x336452,0) if east else (0x356276,0)
    base=(0x455259,16)
    cream=(0xdddcc8,0)
    lamp=(0xfff3d4,9)
    group='06 Crossing | '+key+' '
    section(group+'tread',0,True)

    def cut(p,y):
        return V((p.x,p.y,y))

    def sidepoint(pair,s,dist=0.):
        d=pair[1-s]-pair[s]
        return pair[s]+d*(dist/d.xy.length)

    def triangle(a,b,c):
        # The native concrete remains in situ beneath this wearing course.
        assert (b-a).cross(c-a).z>0
        prism([p-Z*.123 for p in (a,b,c)],[p+Z*.017 for p in (a,b,c)],asphalt,4,base)

    for k,kind in enumerate(modes):
        a,b=rings[k:k+2]
        if kind==1:
            triangle(a[0],b[0],a[1])
            triangle(a[1],b[0],b[1])
        else:
            triangle(a[0],b[0],b[1])
            triangle(a[0],b[1],a[1])
        # Both sides stop at the true grade. Only the reconstructed
        # underground span carries a roof, not the open ramps.
        if kind==2:
            plan=[sidepoint(a,0,-.062),sidepoint(b,0,-.062),
                  sidepoint(b,1,-.062),sidepoint(a,1,-.062)]
            prism([cut(p,soffit) for p in plan],[cut(p,deck-.084) for p in plan],washed,2)
        for side in (0,1):
            def ribbon(near,far):
                pairs=(a,b) if side==0 else (b,a)
                p,q=pairs
                return [sidepoint(p,side,near),sidepoint(q,side,near),
                        sidepoint(q,side,far),sidepoint(p,side,far)]
            wall=ribbon(-.069,.084)
            # Keep the original above-grade wing walls and hedge screens.
            cap=deck-.113 if kind==2 else deck+.047
            prism([v-Z*.126 for v in wall],[cut(v,cap) for v in wall],washed,2)
            edge=ribbon(.084,.185 if east else .284)
            prism([v-Z*.064 for v in edge],[v+Z*.154 for v in edge],kerb,1)
            # Sloping rub rails and the drip line, clipped where the
            # structure disappears into the upper grade.
            p,q=[sidepoint(r,side,.093) for r in (a,b)]
            for h,offset,paint in ((.23,.117,base),(.346,.056,cream),(.986,.149,strip),(1.107,.041,cream)):
                u,v=p+Z*h,q+Z*h
                height=deck-.17-offset*.5
                if u.z>height and v.z>height:continue
                if u.z>height:
                    u=u.lerp(v,(u.z-height)/(u.z-v.z))
                if v.z>height:
                    v=v.lerp(u,(v.z-height)/(v.z-u.z))
                if (u-v).length>.09:beam(u,v,.022,offset,paint)
            # Set drainage along the real cross fall. The grates and joint
            # markings are flush, at millimetre scale.
            offset=.204 if east else .317
            u,v=[sidepoint(r,side,offset)+Z*.034 for r in (a,b)]
            beam(u,v,.057,.008,(0x515b54,23))

    section(group+'vault',0,True)
    for k,kind in enumerate(modes):
        if kind!=2:continue
        a,b=rings[k:k+2]
        for side in (0,1):
            # Longitudinal trunking at the haunches.
            p,q=[cut(sidepoint(r,side,.253),soffit-.076) for r in (a,b)]
            beam(p,q,.12,.12,(0x596769,3),2)
            p,q=[cut(sidepoint(r,side,.426),soffit-.053) for r in (a,b)]
            tube(p,q,.066,(0x879394,3),2,6)
            v=sidepoint(a,side,.099)
            beam(v+Z*.17,cut(v,soffit-.058),.021,.019,grey)
        # Linear fixtures with brackets and diffusers, spaced to the
        # actual module lengths. The wider span carries two parallel rows.
        for fraction in ([.5] if east else [.294,.706]):
            p,q=[cut(r[0].lerp(r[1],fraction),soffit-.049) for r in (a,b)]
            u=p.lerp(q,.234)
            v=p.lerp(q,.766)
            beam(u,v,.296,.098,grey,2)
            beam(u.lerp(v,.031)-Z*.057,v.lerp(u,.031)-Z*.057,.235,.032,lamp,2)
            # Cycles/EEVEE authoring light. HNG2 exports just the
            # diffuser and enclosure. Unity shades these in KyotoFinish.
            light_data=bpy.data.lights.new('%s luminaire %02d'%(key,k),'AREA')
            light_data.shape='RECTANGLE'
            light_data.energy=38. if east else 52.
            light_data.color=(1.,.946,.852)
            light_data.size=(v-u).length*.94
            light_data.size_y=.223
            light_obj=bpy.data.objects.new(light_data.name,light_data)
            light_obj.location=(u+v)*.5-Z*.092
            light_obj.rotation_euler.z=atan2(v.y-u.y,v.x-u.x)
            bpy.data.collections['06 Crossing'].objects.link(light_obj)
            for f in (.058,.931):
                c=u.lerp(v,f)
                tube(c-Z*.048,c+Z*.042,.142,grey,0,6)
        if k%2==0:
            p,q=[cut(sidepoint(a,s,.107),soffit-.014) for s in (0,1)]
            beam(p,q,.095,.036,kerb,2)
    # Cast portal reveals exactly inside the terminal plane. A slim cap
    # runs under the upper deck. No surface spans the walk opening.
    first=modes.index(2)
    for j,edge in enumerate((rings[first],rings[first+12])):
        a,b=edge
        p,q=cut(a,soffit-.046),cut(b,soffit-.046)
        beam(p,q,.241,.126,(0xbab9b0,7),2)
        for s in (0,1):
            foot=sidepoint(edge,s,.141)
            beam(foot-Z*.079,cut(foot,soffit),.198,.211,washed,2)
            for h in (.616,.889,1.162,1.435):
                beam(foot+Z*h,foot+Z*(h+.134),.211,.228,(0xe7c453,12))
            f=V(((b-a).y,-(b-a).x,0)).normalized()
            if j:f=-f
            # Recessed marker on the face of each jamb.
            centre=foot-f*.112+Z*1.86
            beam(centre-Z*.132,centre+Z*.132,.071,.075,(0x87cbb1,9))
    section(group+'joint work',62,True)
    for k,kind in enumerate(modes):
        a,b=rings[k:k+2]
        for side in (0,1):
            p,q=[sidepoint(r,side,.117) for r in (a,b)]
            count=ceil((q-p).length/2.54)
            for i in range(count):
                root=p.lerp(q,(i+.5)/count)
                if root.z<deck-1.32:
                    tube(root+Z*.97,root+Z*1.08,.036,(0xc6b569,3),0,6)
                if kind==2 and i==0:
                    foot=cut(root,soffit-.18)
                    for m in (0,1):
                        box(foot.x,foot.y,foot.z-.038*m,.064,.064,.029,(0x6a7572,3))


def build_kyoto_crossing(qa):
    global frame
    original=frame
    try:
        for item in json.loads((Path(qa)/'Horse'/'site.json').read_text(encoding='utf8')):
            kyoto_crossing_pass(item)
    finally:
        frame=original
