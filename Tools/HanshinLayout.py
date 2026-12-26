"""Add a switchable Blender-only site context to the authored Unity layers.
    blender -b Hanshin-Nigawa.blend --python Tools/HanshinLayout.py -- Context.json Hanshin-Field.blend preview.png
No Context objects or guides take part in the Unity stream or physics.
"""
from pathlib import Path
import importlib.util
import bpy,sys,json,math,random
from mathutils import Vector as V
from math import pi,cos,sin
args=sys.argv[sys.argv.index('--')+1:]
data,output,preview=map(Path,args[:3])
spec=importlib.util.spec_from_file_location('field',Path(__file__).with_name('HanshinBlender.py'))
g=importlib.util.module_from_spec(spec);spec.loader.exec_module(g)
scene=bpy.context.scene
assert Path(bpy.data.filepath).resolve()!=output.resolve()
assert not any(o.get('Reference') for o in scene.objects)
for m in bpy.data.materials:
    if 'rgb' in m:g.material[m['rgb'],m['kind']]=m
start=set(scene.objects)
rng=random.Random(29)
box,beam,tube,mesh=g.box,g.beam,g.tube,g.mesh
def batch(label,world=False):
    g.section('10 Layout | '+label,worldFrame=world)
white=(0xebece2,3)
pool=(0x244d59,5)
palette={'Turf':[0x427737,0x4f853b,0x578b3e,0x508335],
         'Sand':[0xc2a178,0xc6a781,0xc9ae83,0xc0a179],
         'Steeplechase':[0x689140,0x719648,0x709342,0x699038],
         'Infield':[0x728852,0x778c54,0x75894e,0x788f50]}
for kind,geometry in json.loads(data.read_text()).items():
    batch(kind,True)
    pts=geometry['positions'];ix=geometry['faces']
    colors=[]
    for face in ix:
        x,z,h=[sum(pts[k][i] for k in face)/3 for i in range(3)]
        tint=int(math.floor((x+500)/(7 if kind=='Turf' else 18)))%4
        c=palette[kind][tint]
        if kind=='Infield':
            u=g.local(x,z,h)
            c=0x7a9047 if -60<x<205 else 0x778d49
            if u.y>201:c=0x9e9a87
        colors.append((c,1 if kind=='Sand' else 4))
    mesh(pts,ix,colors)
    for j,edge in enumerate(geometry['rails']):
        batch(kind+' rails %d'%j,True)
        for k,(p,q) in enumerate(zip(edge,edge[1:])):
            p,q=V(p),V(q)
            if (p-q).length<.035:continue
            tube(p+g.Z*.87,q+g.Z*.87,.092,white,0,6)
            beam(p-g.Z*.042,p+g.Z*.87,.07,.077,g.jade)
            if k%2==0:beam(p+g.Z*.55,p+g.Z*.835,.094,.101,white)
batch('Grandstand decks')
box(179,296,-.119,362,110,.238,(0xbab6a9,1))
box(168.35,233,-.33,324,31,.60,(0xaaa79b,1))
for h in [8.308,14.16,19.70,25.20,28.05]:
    box(169.35,241.5,h-.16,314.7,33.4,.32,g.con)
    box(169.35,224.84,h+.33,314.7,.24,1.0,(0xb7c3bd,3))
    for x in range(16,327,10):beam((x,225.06,h-.27),(x,228.4,h-1.39),.235,.28,g.steel)
box(169.35,235.3,33.1,316,47,.51,(0x878d8c,3))
for j in range(77):
    x=12.3+j*4.12
    box(x,235,33.388,.096,46.55,.1,g.steel)
    beam((x,212,32.86),(x,235.4,31.08),.21,.25,g.light)
    beam((x,235.4,31.08),(x,256.1,32.78),.21,.25,g.light)
for j in range(25):
    x=12+314.7*j/24
    for n in [228.6,245.1,258.15]:
        box(x,n,16.51,.61,.84,33.02,g.con)
    if j==24:break
    for k,h in enumerate([0,5.55,11.1,16.65,22.2,27.75]):
        for rear in [True,False]:
            n=258.15 if rear else 228.85+(.82 if k%2 else 0)
            if k==0 and j in (0,11,12,23):continue
            if rear and k==1 and j==16:continue
            eye=(0x668391 if (k+j)%3 else 0x506c7d,5)
            box(x+6.555,n,h+2.83,12.51,.27,4.37,eye)
            box(x+6.555,n,h+.5,12.51,.65,1.00,g.con)
            box(x+6.555,n,h+5.18,12.51,.73,.74,g.light)
            for s in range(1,7):
                box(x+.28+s*1.79,n,h+2.92,.077,.44,4.1,g.steel)
batch('Outside seating sections')
# Design envelopes for the retained banks. The Unity seats use the original
# surveyed 66 patch layout, shape and collision; these blocks communicate scale.
for j in range(24):
    x=15+j*12.98
    if j in (10,11,12):continue
    for row in range(14):
        h=.171*(row+1)
        n=211+row*.867
        box(x+5.5,n,h*.5,10.99,.879,h,g.con)
        for k in range(16):
            u=x+(k+.5)*.688
            c=(rng.choice([0x69767b,0x7b8581,0x667378,0x59696e]),2)
            box(u,n,h+.244,.085,.209,.468,g.steel)
            box(u,n,h+.455,.475,.427,.065,c)
            box(u,n+.20,h+.655,.464,.068,.424,c)
    for n in (211,217,223):
        z=(n-210)*.19
        tube((x,n,z-.32),(x,n,z+.94),.07,g.steel)
    tube((x,211,1.13),(x,223,3.41),.087,g.steel)
batch('Paddock')
def ring(a,b,t,h):
    return g.xy(204+a*cos(t),304+b*sin(t),h)
for k in range(112):
    a=k*pi/56;b=(k+1)*pi/56
    gap=abs(sin((a+b)*.5))<.13
    mesh([g.xy(204,304,.045),ring(24,9.8,a,.045),ring(24,9.8,b,.045)],[(0,1,2)],(0x548676,4))
    for x,y,p,q,h,c in [(24,9.8,29.4,15.2,.054,(0xaa7057,6)),(29.4,15.2,30.55,16.35,.074,g.tile)]+[
        (30.55+i*1.24,16.35+i*1.24,31.79+i*1.24,17.59+i*1.24,.074 if gap else .074+.165*(i+1),g.tile) for i in range(3)]:
        top=[ring(x,y,a,h),ring(p,q,a,h),ring(p,q,b,h),ring(x,y,b,h)]
        g.prism([v-g.Z*(h+.013) for v in top],top,c)
    if gap:continue
    for x,y,z in [(24,9.8,.98),(29.4,15.2,.98),(34.27,20.07,1.39)]:
        def coord(t,h):return (204+x*cos(t),304+y*sin(t),h)
        tube(coord(a,z),coord(b,z),.042,white)
        if k%3==0:tube(coord(a,.03),coord(a,z),.042,white)
batch('Course furniture')
for x in [135,151,167]:box(x,94,6.2,.56,1,12.4,g.con)
box(151,94,9.8,39,1.21,9.56,g.ink)
box(151,94.63,9.72,38,.135,8.68,pool)
for x in range(134,170,3):box(x,94.75,9.4,2.42,.164,6.8,(0x30434b,0))
for row in range(4):
    for u in range(94,200,7):
        box(u,69+row*3,.65,6.9,1.43,1.67,(0x3c5f31,4))
g.flush()
for o in set(scene.objects)-start:
    o['Reference']=True
    o['Hanshin']=False
    o['Purpose']='DCC scale proxy, no runtime export. See HANSHIN_NIGAWA_20261226.md'
for o in scene.objects:
    if o.type=='CURVE':o.hide_set(True);o.hide_render=True
cam=bpy.data.cameras.new('Layout overview');cam.lens=38;cam.clip_start=12;cam.clip_end=14000
o=bpy.data.objects.new('Layout overview',cam)
scene.collection.objects.link(o);o.location=V((310.,1150.,545.))
o.rotation_euler=(V((16.,54.,-8.))-o.location).to_track_quat('-Z','Y').to_euler()
scene.camera=o
if not scene.world:scene.world=bpy.data.worlds.new('Hanshin Sky')
scene.world.color=(.503,.618,.735)
scene['Scope']='01-08 authored and exported. 09 profile overlays are hidden by default. 10 reconstructed measurements for Blender scale only.'
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        space=area.spaces.active
        space.region_3d.view_location=V((10,41,1))
        space.region_3d.view_distance=725
        space.region_3d.view_rotation=o.rotation_euler.to_quaternion()
        space.overlay.show_overlays=False
scene.render.resolution_x=2560;scene.render.resolution_y=1440;scene.render.resolution_percentage=100
scene.render.engine='BLENDER_WORKBENCH'
sh=scene.display.shading;sh.light='STUDIO';sh.color_type='MATERIAL';sh.show_cavity=True
sh.cavity_type='WORLD';sh.show_shadows=False
scene.view_settings.view_transform='Standard'
scene.view_settings.exposure=.42
scene.render.image_settings.file_format='PNG';scene.render.filepath=str(preview)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(output),compress=True)
bpy.ops.wm.open_mainfile(filepath=str(output))
print('LAYOUT',[(c.name,len(c.objects)) for c in bpy.data.collections],flush=True)
bpy.ops.render.render(write_still=True)
