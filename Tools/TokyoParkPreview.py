"""Isolated colour and sightline proofs for authoring. No exported scene edits."""
import bpy
from mathutils import Vector
from pathlib import Path
import csv
import sys

folder=Path(bpy.data.filepath).parent
scene=bpy.context.scene
scene.render.engine='BLENDER_WORKBENCH'
scene.render.resolution_x=1100
scene.render.resolution_y=630
scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG'
scene.display.render_aa='5'
shading=scene.display.shading
shading.color_type='MATERIAL'
shading.light='STUDIO'
shading.show_specular_highlight=True
shading.show_cavity=True
shading.cavity_type='BOTH'
shading.show_object_outline=False
shading.show_shadows=True
shading.shadow_intensity=.43
shading.background_type='WORLD'
scene.world=bpy.data.worlds.new('Proof sky')
scene.world.color=(.55,.77,.91)
scene.view_settings.view_transform='Standard'
camera=bpy.data.cameras.new('Proof eye')
eye=bpy.data.objects.new('Proof camera',camera)
scene.collection.objects.link(eye)
scene.camera=eye
camera.clip_start=.036
camera.clip_end=1180.
camera.lens=24
bpy.ops.mesh.primitive_plane_add(size=340.,location=(0.,0.,0.))
testplate=bpy.context.object
mat=bpy.data.materials.new('Frame of reference')
testplate.data.materials.append(mat)
def vertex(row,k):
    return Vector(tuple(float(row[k+suffix])for suffix in 'xzy'))
names={'ParkRoses':-3.45173,'ParkGarden':-.3219,'ParkGate':-.3219,'ParkHurdle2':-.5892,'ParkHurdle3':0.,
       'ParkRail':-1.01517,'ParkCrossing':-1.01517,'ParkMarket':-.58631,'ParkKitchen':-.58631,
       'ParkStable':-.01413,'ParkBarns':-.01413,'ParkCanopy':-2.746,'ParkWater':-1.583227}
if '--' in sys.argv:
    only=sys.argv[sys.argv.index('--')+1:]
    names={k:v for k,v in names.items() if k in only}
for row in csv.DictReader((folder/'shots.csv').open(encoding='utf8')):
    name=row['name']
    if name not in names:continue
    eye.location=vertex(row,'e')
    target=vertex(row,'t')
    eye.rotation_euler=(target-eye.location).to_track_quat('-Z','Y').to_euler()
    testplate.location=Vector((target.x,target.y,names[name]-.007))
    mat.diffuse_color=(.42,.388,.333,1.) if name in ['ParkKitchen','ParkMarket'] else (.174,.315,.107,1.)
    scene.render.filepath=str(folder/(name+'_proof.png'))
    bpy.ops.render.render(write_still=True)
