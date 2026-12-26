"""Blender -b -t 4 -P Tools/KyotoParkPreview.py -- QA [shot ...]
Engineering review with local ground guides only. Unity applies the final
atmosphere, seasonal materials, character controller and native structures.
"""
import bpy
import csv
import sys
import numpy as np
from pathlib import Path
from math import radians
from mathutils import Vector as V

argv=sys.argv[sys.argv.index('--')+1:]
qa=Path(argv[0])
folder=qa/'Park'
bpy.ops.wm.open_mainfile(filepath=str(folder/'Park.blend'))
sc=bpy.context.scene
if (folder.parent/'Horse'/'site.json').exists():
    g={'__name__':'pass_review','crowns':[]}
    for src in ('HanshinBlender','KyotoCrossing'):
        path=Path(__file__).resolve().parent/(src+'.py')
        exec(compile(path.read_text(encoding='utf8'),str(path),'exec'),g)
    g.update(U=1.,N=0.)
    g['build_kyoto_crossing'](qa)
    g['flush']()
sc.render.resolution_x=2560
sc.render.resolution_y=1440
sc.render.resolution_percentage=100
sc.render.engine='CYCLES'
sc.cycles.samples=2
sc.cycles.max_bounces=1
sc.cycles.device='CPU'
sc.cycles.use_denoising=True
sc.render.threads_mode='FIXED'
sc.render.threads=4
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGB'
sc.render.use_persistent_data=True
for prefix,col in [('base_lm',(.18,.22,.073,1)),('turf_lm',(.193,.31,.06,1)),('dirt_lm',(.471,.31,.184,1))]:
    coords=[]
    for i in range(2):
        source=qa/'Survey'/(prefix+'0'+str(i)+'-triangles.csv')
        coords.extend(np.loadtxt(source,delimiter=',',skiprows=1)[:,1:].reshape(-1,5)[:,[0,2,1]].tolist())
    m=bpy.data.meshes.new(prefix)
    m.from_pydata(coords,[],np.arange(len(coords)).reshape(-1,3)[:,[0,2,1]].tolist())
    ob=bpy.data.objects.new(prefix,m)
    sc.collection.objects.link(ob)
    p=bpy.data.materials.new('Local guide')
    p.diffuse_color=col
    p.use_nodes=True
    p.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=col
    m.materials.append(p)
sun=bpy.data.lights.new('Sun','SUN')
sun.energy=2.05
sun.angle=.045
ob=bpy.data.objects.new('Key',sun)
ob.rotation_euler=(.38,-.49,.25)
sc.collection.objects.link(ob)
sc.world=bpy.data.worlds.new('Sky')
sc.world.color=(.47,.58,.81)
sc.world.use_nodes=True
sc.world.node_tree.nodes.get('Background').inputs['Color'].default_value=(.64,.76,.85,1.)
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
cam=bpy.data.cameras.new('Check')
ob=bpy.data.objects.new('Review',cam)
sc.collection.objects.link(ob)
sc.camera=ob
cam.clip_end=1300
cam.sensor_fit='VERTICAL'
cam.sensor_height=24
requested=argv[1:] or ['BentenGate','BentenLake','KyotoDitch','KyotoBank']
for source in (folder,folder.parent/'Horse'):
    if not (source/'shots.csv').exists():continue
    for row in csv.DictReader((source/'shots.csv').read_text(encoding='utf8').splitlines()):
        if row['name'] not in requested:continue
        p=V([float(row['e'+k]) for k in 'xzy'])
        q=V([float(row['t'+k]) for k in 'xzy'])
        cam.angle_y=radians(float(row['fov']))
        ob.location=p
        ob.rotation_euler=(q-p).to_track_quat('-Z','Y').to_euler()
        sc.render.filepath=str(folder/(row['name']+'.png'))
        bpy.ops.render.render(write_still=True)
