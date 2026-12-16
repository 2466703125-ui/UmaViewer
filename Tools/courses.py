"""Generate daytime track manifests from local TW resources. Pass --stage to copy missing bundles."""
import argparse
import json
import shutil
import sqlite3
from pathlib import Path
import UnityPy
from course_horizon import outside_foliage

base = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--source', type=Path, help='Client directory containing dat (overrides the TW profile)')
parser.add_argument('--stage', action='store_true')
parser.add_argument('--panel', action='store_true', help='Build weather and finish gate options')
args = parser.parse_args()
if args.stage:
    if args.source:
        source_dat = args.source / 'dat'
    else:
        profile = base.parent / 'RaceViewer' / 'ResourceProfiles.json'
        if not profile.is_file():
            parser.error('Use --source <client directory> or configure the RaceViewer TW profile')
        source_dat = profile.parent / json.loads(profile.read_text(encoding='utf-8-sig'))['tw']['assets']
data = base.parent / 'tests/TW-data'
db = sqlite3.connect((data/'meta').as_uri()+'?mode=ro&immutable=1', uri=True)
seen = set()

def local(name):
    row = db.execute('select h,d,l from a where n=?',(name,)).fetchone()
    if not row or not row[0].isalnum():
        raise ValueError(name)
    h,deps,size = row
    rel = Path('dat')/h[:2]/h
    path = data/rel
    if name not in seen:
        if not path.exists() and args.stage:
            source = source_dat/h[:2]/h
            if source.stat().st_size != size:
                raise ValueError('Incorrect source size ' + name)
            path.parent.mkdir(parents=True,exist_ok=True)
            shutil.copyfile(source,path)
        if path.stat().st_size != size:
            raise ValueError('Incomplete ' + name)
        for dep in filter(None, (deps or '').split(';')):
            local(dep)
        seen.add(name)
    return str(path)

def recipe(cid, code='112'):
    files = {}
    for n, in db.execute('select n from a where n like ?', ('%/race'+cid+'/%',)):
        short = n.rsplit('/',1)[-1]
        if short in files:
            raise ValueError('ambiguous asset '+short)
        files[short] = n

    def objects(short):
        return UnityPy.load(local(files[short])).objects

    spec = next(o.read_typetree() for o in objects(f'ast_race{cid}_{code}')
                if o.type.name=='MonoBehaviour')
    variant = spec['courseBaseResourceId']
    prefix = f'pfb_env_race{cid}_'
    main = prefix + f'0000_{variant:03}'
    prefabs = [main]
    grass = prefix + f'0001_{variant:03}'
    if grass in files:
        prefabs.append(grass)
    prefabs.append(prefix + '6000_%03d' % spec['treeResourceId'])
    # Select only the day audience and parked cars. Exclude gates, loops and cutscene stages.
    for category,version in [('7',spec['audiencePrefabId']),('100',spec['CarPrefabId'])]:
        if category=='100' and not spec['IsUseCar']:
            continue
        prefabs += sorted(k for k in files if k.startswith(prefix+category)
                          and k.endswith('_%03d' % version))
    for name in prefabs:
        local(files[name])

    # Resolve each logical material slot using the main prefab's own CAB/path ID.
    materials = {}
    table = None
    for short in [main]+[k for k in files if k.startswith(f'mtl_env_race{cid}_0000_')]:
        for obj in objects(short):
            if obj.type.name=='Material':
                materials[obj.assets_file.name,obj.path_id] = obj.read().m_Name
            if obj.type.name=='MonoBehaviour' and short==main:
                script = obj.read_typetree()
                if '_assetTable' in script:
                    table = {r['Key']:r['Value'] for r in script['_assetTable']['list']}
                    cabs = [obj.assets_file.name]+[e.path.rsplit('/',1)[-1] for e in obj.assets_file.externals]
    bindings = []
    for field,prop in [('swapTextures','_MainTex'), ('swapSubTextures','_SubTex')]:
        for row in spec[field]:
            ref = table[row['materialName']]
            mat = materials[cabs[ref['m_FileID']],ref['m_PathID']]
            bindings.append(dict(material=mat,property=prop,texture=files[row['textureName']]))
    bindings.append(dict(material=f'mtl_env_race{cid}_7000_{variant:03}_alpha00',property='_MainTex',
                         texture=files[f'tex_env_race{cid}_7000_%03d_alpha00' % spec['audienceTextureId']]))
    assert len(bindings)==len({(b['material'],b['property']) for b in bindings})
    for b in bindings:
        local(b['texture'])
    dome = 'race'+(cid if spec['skydomeUseCourseId'] else '00000')
    sky = f'3d/env/race/{dome}/{dome}_9000/pfb_env_{dome}_9000_%03d' % spec['skydomeResourceId']
    local(sky)
    return dict(prefabs=[files[k] for k in prefabs], bindings=bindings, sky=sky,
                shadow=spec['GlobalLightMapParam']['LightmapShadowColor'],
                sunlight=spec['GlobalLightMapParam']['LightmapColor'],
                fogHeight=spec['GlobalFogShaderParam']['FogMaxHeight'],
                haze=spec['GlobalFogShaderParam']['FogColor'])

resources = base/'Assets/Resources'
if args.panel:
    from course_options import generate
    generate(resources, data, db, local, recipe)
    print(len(seen),'distinct bundles checked')
    raise SystemExit
out = resources/'CourseDay'
out.mkdir(exist_ok=True)
for n, in db.execute("select n from a where n like 'race/env/race_____/ast_race%_112' order by n"):
    cid = n.split('/')[2][4:]
    spec = recipe(cid)
    if cid=='10001':
        assert spec == json.loads((resources/'SapporoDay.json').read_text()), 'Sapporo baseline changed'
    else:
        trees = next(k for k in spec['prefabs'] if '_6000_' in k)
        spec['distantTrees'] = outside_foliage(
            UnityPy.load(local(spec['prefabs'][0])).objects,
            UnityPy.load(local(trees)).objects)
        (out/(cid+'.json')).write_text(json.dumps(spec,indent=2)+'\n',encoding='utf8')
    print(cid,len(spec['prefabs']),len(spec['bindings']))
print(len(seen),'distinct bundles checked')
