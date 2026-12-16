"""Rebuild the Sapporo day recipe from local TW data. No game files are edited."""
from pathlib import Path
import json
import sqlite3
import sys
import UnityPy

base = Path(__file__).resolve().parents[1]
data = Path(sys.argv[1]).resolve()
db = sqlite3.connect((data / 'meta').as_uri() + '?mode=ro&immutable=1', uri=True)
files = {}
for n,h in db.execute("select n,h from a where n like '%/race10001/%'"):
    short = n.rsplit('/', 1)[-1]
    if short in files:
        raise ValueError('ambiguous asset ' + short)
    files[short] = (n, data/'dat'/h[:2]/h)

def objects(short):
    return UnityPy.load(str(files[short][1])).objects

def script(short):
    return next(o.read_typetree() for o in objects(short) if o.type.name == 'MonoBehaviour')

spec = script('ast_race10001_112')
assert spec['courseBaseResourceId'] == 2 and spec['treeResourceId'] == 100
main = 'pfb_env_race10001_0000_002'
prefabs = [main, 'pfb_env_race10001_0001_002', 'pfb_env_race10001_6000_100']
prefabs += sorted(k for k in files if k.startswith('pfb_env_race10001_7') and
                  k.endswith('_%03d' % spec['audiencePrefabId']))
assert len(prefabs) == 9

# Resolve the prefab's serialized asset table by CAB and path ID, including external materials.
materials = {}
for short in [main] + [k for k in files if k.startswith('mtl_env_race10001_0000_')]:
    for obj in objects(short):
        if obj.type.name == 'Material':
            materials[(obj.assets_file.name, obj.path_id)] = obj.read().m_Name
        if obj.type.name == 'MonoBehaviour' and short == main:
            table = obj.read_typetree()['_assetTable']['list']
            cabs = [obj.assets_file.name] + [e.path.rsplit('/',1)[-1] for e in obj.assets_file.externals]

slots = {}
for row in table:
    if 'material_' in row['Key']:
        ref = row['Value']
        slots[row['Key']] = materials[(cabs[ref['m_FileID']],ref['m_PathID'])]
bindings = []
for field,prop in [('swapTextures','_MainTex'), ('swapSubTextures','_SubTex')]:
    for row in spec[field]:
        bindings.append(dict(material=slots[row['materialName']], property=prop,
                             texture=files[row['textureName']][0]))
bindings.append(dict(material='mtl_env_race10001_7000_002_alpha00',property='_MainTex',
                     texture=files['tex_env_race10001_7000_%03d_alpha00' % spec['audienceTextureId']][0]))
assert len(bindings) == len({(b['material'], b['property']) for b in bindings}) == 13
out = base / 'Assets/Resources/SapporoDay.json'
out.parent.mkdir(exist_ok=True)
assert spec['skydomeUseCourseId'] == 0 and spec['skydomeResourceId'] == 112
out.write_text(json.dumps(dict(prefabs=[files[k][0] for k in prefabs], bindings=bindings,
    sky='3d/env/race/race00000/race00000_9000/pfb_env_race00000_9000_112',
    shadow=spec['GlobalLightMapParam']['LightmapShadowColor'],
    sunlight=spec['GlobalLightMapParam']['LightmapColor'],
    fogHeight=spec['GlobalFogShaderParam']['FogMaxHeight'],
    haze=spec['GlobalFogShaderParam']['FogColor']),indent=2)+'\n',encoding='utf8')
print(out, len(prefabs), len(bindings))
