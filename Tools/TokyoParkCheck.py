"""Standalone authoring check. Blender -b -P TokyoParkCheck.py -- <QA root>."""
import bpy
import sys
from pathlib import Path

qa=Path(sys.argv[sys.argv.index('--')+1])
folder=qa/'Park'
def load_source(path):
    exec(compile(path.read_text(encoding='utf-8-sig'),str(path),'exec'),globals())
tools=Path(__file__).resolve().parent
if __name__=='__main__':
    __name__='tokyo_park_test'
    load_source(tools/'HanshinBlender.py')
    load_source(tools/'HanshinVision.py')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.unit_settings.system='METRIC'
    jp=bpy.data.fonts.load('C:/Windows/Fonts/YuGothB.ttc')
    latin=bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf')
    blendfile=folder/'Park.blend'
    binary=folder/'Park.bytes'
    load_source(tools/'TokyoPark.py')
    build_tokyo_park(qa)
    flush()
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(blendfile),compress=True)
    bpy.ops.wm.open_mainfile(filepath=str(blendfile))
    export()
