"""Stand-only bake, physical equality and path probes. See KYOTO_STAND.md."""
import sys
from pathlib import Path
import math
import random
from collections import Counter
import bpy
import numpy as np
from mathutils import Vector

args = sys.argv[sys.argv.index('--')+1:]
qa = Path(args[0])
folder = qa/'Stand'
folder.mkdir(parents=True,exist_ok=True)
tools = Path(__file__).resolve().parent
sys.path.insert(0, str(tools))
sys.dont_write_bytecode = True

import TokyoStandAudit as audit

audit.PREFIXES=('01 Kyoto | ', '02 Kyoto | ', '03 Kyoto | ')
standalone = len(args)==1 or args[1]=='--preview'
if not standalone and len(args)>2:
    raise ValueError('Pass either an existing asset to audit, or --preview and shot names')
asset = folder/'Standalone.bytes' if standalone else Path(args[1])
if standalone:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    d={'__name__':'k_stand_test'}
    for name in ('HanshinBlender.py','HanshinVision.py','KyotoStand.py'):
        src=tools/name
        d['__file__']=str(src)
        exec(compile(src.read_text(encoding='utf-8-sig'),str(src),'exec'),d)
    d.update(U=1.,N=0.,jp=bpy.data.fonts.load('C:/Windows/Fonts/YuGothB.ttc'),
             latin=bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf'),
             binary=asset,rng=random.Random(10008))
    d['build_kyoto_stand'](qa)
    d['flush']()
    bpy.context.view_layer.update()
    d['export']()

def samples(report, geometry, tag='export'):
    """Dense support and body probes, in both directions, in Blender XYZ."""
    failures = []
    summary=[]
    for name, path in report.items():
        for order in (1,-1):
            route=path[::order]
            prev=route[0].z
            samples=0
            maxstep=length=0.
            count=len(failures)
            for j,(a,b) in enumerate(zip(route,route[1:])):
                dist=math.hypot(a.x-b.x,a.y-b.y)
                length+=dist
                num=max(1, math.ceil(dist/.111))
                lo=np.minimum(a,b)-(.38,.38,.9)
                hi=np.maximum(a,b)+(.38,.38,2.45)
                near=[p for p in geometry if all(p[3]<hi) and all(p[4]>lo)]
                f=[(p[1],p[2]) for p in near if p[0]==1]
                g=[(p[1],p[2]) for p in near if p[0]==2]
                for i in range(num+1):
                    pt=a.lerp(b,i/num)
                    samples+=1
                    support=[]
                    for part,tree in f:
                        hit,norm,_,_=tree.ray_cast((pt.x,pt.y,prev+.269),(0,0,-1),.80)
                        if hit is not None and norm.z>.86:
                            support.append(hit.z)
                    if not support or abs(max(support)-pt.z)>.55:
                        failures.append((name,order,j,'miss',*pt,prev))
                        prev=pt.z
                        continue
                    pt.z=max(support)
                    diff=abs(pt.z-prev)
                    maxstep=max(maxstep,diff)
                    if diff>.235:
                        failures.append((name,order,j,'step',*pt,prev))
                    prev=pt.z
                    for part,tree in g:
                        for off in (.358,.52,.85,1.18,1.50,1.67):
                            hit=tree.find_nearest((pt.x,pt.y,pt.z+off),.31)[0]
                            if hit is not None:
                                failures.append((name,order,j,part,*pt,*hit))
                                break
                if abs(prev-b.z)>.235:
                    failures.append((name,order,j,'endpoint',*b,prev))
            summary.append([name,order,round(length,3),samples,round(maxstep,4),len(failures)-count])
            if tag == 'export' or count<len(failures):
                print('KSTAND_PATH',*summary[-1],flush=True)
    audit.write_table(folder/f'stand-{tag}-routes.csv','route,order,horizontalMetres,samples,maxStep,faults',summary)
    audit.write_table(folder/f'stand-{tag}-faults.csv','route,order,leg,issue,x,z,y,hitX_or_previous,hitZ,hitY',failures)
    print('KSTAND_PROBES',len(summary),sum(s[3] for s in summary),len(failures))
    if failures:
        raise ValueError(failures[:5])


inventory=Counter()
for row in audit.read_rows(folder/'seating.csv'):
    inventory[row['zone']]+=int(row['seats'])
for zone,total in [('Smart A',1314),('Smart B',1698),('Smart C',544),
                   ('Reserved A',576),('Reserved B',586),('Private fifth',904),('Private sixth',404)]:
    assert inventory[zone]==total, (zone,inventory[zone])
print('KSTAND_CHAIRS',inventory)
paths={}
for row in audit.read_rows(folder/'routes.csv'):
    paths.setdefault(row['run'],[]).append(Vector(tuple(float(row[k]) for k in 'xzy')))
assert len(paths)>=18
for row in audit.read_rows(folder/'spots.csv'):
    point=Vector(tuple(float(row[k]) for k in 'xzy'))
    paths['B-'+row['en']]=[point,point]
def side_aisles():
    # Additional cross-section probes are independent of the Unity routes.
    # An aisle bisected by a handrail is measured separately on each side.
    a=math.radians(8.75)
    def point(x,n,h):
        return Vector(((x-153)*math.cos(a)+(n+171)*math.sin(a),
                       (n+171)*math.cos(a)-(x-153)*math.sin(a), h+.14))
    check={}
    for lo,hi,num in ((17,54,2),(62,101,2),(110,171,4),(179,211,2),
                      (-191,-157,2),(-149,-100,3),(-92,-53,2),(-45,-12,2)):
        for j in range(num+1):
            x=lo+1.25+j*(hi-lo-2.5)/num
            check[f'Open-{lo}-{j}']=[point(x,n,h) for n,h in
                ((1.25,0.), (2.,0.),(13.4,4.8),(17.4,4.8),(27.66,9.6),(29.45,9.6))]
    for lo,hi,num,face,h,rows in ((18,103,7,8.8,15.84,7),
                                (103,218,7,8.8,15.84,7),
                                (-190,-17,12,13.2,21.30,7),
                                (-190,-29,12,13.2,26.76,4)):
        for j in range(num+1):
            for d in ((0.,) if j in (0,num) else (-.592,.592)):
                x=lo+1.25+j*(hi-lo-2.5)/num+d
                check[f'Inside-{h}-{lo}-{j}-{d}']=[point(x,n,y) for n,y in
                    ((face+.98,h-.29*rows),(face+2.,h-.29*rows),
                     (face+2.+1.72*rows,h),(face+3.10+1.72*rows,h))]
    return check


geometry=audit.load_hng2(asset,folder)
samples(paths,geometry)
samples(side_aisles(),geometry,'aisles')



def preview():
    scn=bpy.context.scene
    scn.render.engine='BLENDER_WORKBENCH'
    scn.render.resolution_x=2560
    scn.render.resolution_y=1440
    scn.render.resolution_percentage=100
    scn.render.image_settings.file_format='PNG'
    scn.display.render_aa='5'
    shading=scn.display.shading
    shading.color_type='MATERIAL'
    shading.light='STUDIO'
    shading.show_specular_highlight=True
    shading.show_cavity=True
    shading.cavity_type='BOTH'
    shading.show_object_outline=False
    shading.show_shadows=True
    shading.shadow_intensity=.43
    shading.background_type='WORLD'
    scn.world=bpy.data.worlds.new('Neutral sky')
    scn.world.color=(.56,.73,.84)
    scn.view_settings.view_transform='Standard'
    camera=bpy.data.cameras.new('Kyoto proof')
    eye=bpy.data.objects.new('Stand sightlines',camera)
    scn.collection.objects.link(eye)
    scn.camera=eye
    camera.clip_end=1500.
    def point(row,key):return Vector(tuple(float(row[key+k]) for k in 'xzy'))
    for row in audit.read_rows(folder/'shots.csv'):
        name=row['name']
        if name not in args[2:]:
            continue
        eye.location=point(row,'e')
        target=point(row,'t')
        eye.rotation_euler=(target-eye.location).to_track_quat('-Z','Y').to_euler()
        camera.angle=math.radians(float(row['fov'])*1.25)
        scn.render.filepath=str(folder/(name+'-proof.png'))
        bpy.ops.render.render(write_still=True)


if '--preview' in args:
    preview()
