"""Blender 5.2 headless. Pass -- QA_DIR Fuchu.blend TokyoFuchu.bytes.
Layers are authored at 1 m. The stock circuit is a local survey reference only.
"""
import bpy, sys, os, csv, struct, math, time, json, random
import numpy as np
from pathlib import Path
from mathutils import Vector as V
args=sys.argv[sys.argv.index('--')+1:]
qa,save,out=map(Path,args[:3])
tools=Path(__file__).resolve().parent
preview='--prototype' in args
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=1
scene.render.resolution_x=2560;scene.render.resolution_y=1440;scene.render.resolution_percentage=100
scene['Course']='JRA Tokyo, Fuchu. Spring 2025 A. X east, Y north, Z up. Datum = turf finish.'
scene['Sources']='See TOKYO_FUCHU.md and the three layer reports. Original course render meshes are not part of the authored stream.'
bpy.context.preferences.filepaths.save_version=0
fonts=dict(jp=bpy.data.fonts.load('C:/Windows/Fonts/YuGothB.ttc'),latin=bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf'))
def load(src,d):
    d['__file__']=str(src)
    exec(compile(src.read_text(encoding='utf-8-sig'),str(src),'exec'),d)
def build(layer,func):
    print('FUCHU_BUILD',layer,flush=True)
    d={'__name__':'fuchu_authoring','crowns':[]}
    load(tools/'HanshinBlender.py',d)
    load(tools/'HanshinVision.py',d)
    d.update(**fonts,binary=out,rng=random.Random(10006))
    src=tools/layer
    if preview and layer=='TokyoStand.py':src=qa/'Stand'/'StandProto.py'
    load(src,d)
    d[func](qa);d['flush']()
    return d
if '--link-only' not in args:
    build('TokyoStand.py','build_tokyo_stand')
    build('TokyoBasement.py','build_basement')
    build('TokyoAccess.py','build_access')
    build('TokyoPark.py','build_tokyo_park')
d=build('TokyoVision.py','build_tokyo_vision')
if (tools/'TokyoContext.py').is_file() and '--no-context' not in args:
    build('TokyoContext.py','build_context')
bpy.context.view_layer.update()
d['export']()
# Neutral metrology reference, not a copy of any stock texture or of the private viewer.
ref=bpy.data.collections.new('00 Survey | track datum (local guide, not exported)')
scene.collection.children.link(ref)
def guide(name,paths,rgb):
    vs=[];fs=[]
    for n in paths:
        arr=np.loadtxt(qa/'Survey'/(n+'-triangles.csv'),delimiter=',',skiprows=1)[:,1:].reshape(-1,5)[:,[0,2,1]]
        if n=='base_lm00':arr=np.delete(arr,np.r_[244*3:250*3,301*3:302*3,310*3:313*3,315*3:319*3,357*3:366*3,385*3:388*3,400*3:403*3],axis=0)
        if n=='base_lm01':arr=np.delete(arr,np.arange(3276*3,3278*3),axis=0)
        vs.extend(arr.tolist())
    fs=np.arange(len(vs)).reshape(-1,3)[:,[0,2,1]].tolist()
    me=bpy.data.meshes.new(name);me.from_pydata(vs,[],fs);me.update()
    mat=d['mat']((rgb,0));me.materials.append(mat)
    ob=bpy.data.objects.new(name,me);ref.objects.link(ob);ob.hide_select=True
guide('A | Turf', ['turf_lm00','turf_lm01'],0x7c9943)
guide('Sand', ['dirt_lm00','dirt_lm01'],0xc4aa81)
guide('Ground', ['base_lm00','base_lm01'],0x698448)
guide('Railings', ['fence0'+str(i)+suffix for i in range(1,9) for suffix in ('','_H')]+[p.name.removesuffix('-triangles.csv') for p in (qa/'Survey').glob('rachi_*-triangles.csv') if p.name[6:8] not in ('01','05') and 'shadow' not in p.name],0xe8e4d4)
for title,pos,target in [('01 Overview',(92,735,518),(-12,25,1)),('02 Fuji',(-204,104,16),(-78,250,16)),('03 Vision',(-83,150,6),(-90,87,6)),('04 Memorial',(104,169,11),(171,266,18))]:
    cam=bpy.data.cameras.new(title);cam.lens=32;cam.clip_end=15000
    ob=bpy.data.objects.new(title,cam);scene.collection.objects.link(ob)
    ob.location=pos;ob.rotation_euler=(V(target)-V(pos)).to_track_quat('-Z','Y').to_euler()
    if title.startswith('01'):scene.camera=ob
sun=bpy.data.lights.new('May noon','SUN');sun.energy=2.6;sun.angle=.022
ob=bpy.data.objects.new(sun.name,sun);scene.collection.objects.link(ob);ob.location=(0,0,100);ob.rotation_euler=(.23,-.33,-.1)
world=bpy.data.worlds.new('Tokyo daylight');scene.world=world
world.color=(.45,.57,.72)
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        view=area.spaces.active;view.clip_end=15000;view.clip_start=.10;view.region_3d.view_distance=655
        view.shading.color_type='MATERIAL';view.shading.light='STUDIO';view.overlay.show_overlays=False
        view.region_3d.view_rotation=(V((-60,80,13))-V((-309,-550,422))).to_track_quat('-Z','Y')
        view.region_3d.view_location=(-60,80,13)
bpy.ops.wm.save_as_mainfile(filepath=str(save),compress=True)
bpy.ops.wm.open_mainfile(filepath=str(save))
rows=[]
for o in bpy.context.scene.objects:
    if o.type!='MESH' or not o.get('Hanshin'):continue
    m=o.data
    assert len(m.polygons)>0 and len(m.attributes['Surface'].data)==len(m.polygons)
    rows.append((o.name,len(m.vertices),len(m.loop_triangles),int(o['Distance'])))
with (qa/'Authored.csv').open('w',encoding='utf8',newline='') as f:
    w=csv.writer(f);w.writerow(('group','verts','tri','LOD'));w.writerows(sorted(rows))
print('TOKYO_REOPENED',len(rows),sum(x[2] for x in rows),save,flush=True)
