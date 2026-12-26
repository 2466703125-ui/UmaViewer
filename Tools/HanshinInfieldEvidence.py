"""Validate the archived Hanshin 2K runs, preserve per-leg evidence for the tour.
Run with the directory containing Verify.ps1. No installed game data is needed.
"""
import csv, json, hashlib, math, re, struct, sys
from collections import defaultdict
from pathlib import Path
qa=Path(sys.argv[1])
def rows(path):
    with (qa/path).open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
def read(path):return (qa/path).read_text('utf8',errors='replace')
def inside(d,what):
    data=rows(d+'/'+what+'.csv')
    assert data,(d,what)
    return data
def ok(data,n,keys='ok'):
    assert len(data)==n,(len(data),n)
    for v in data:assert all(v[k]=='True' for k in keys.split()),v
def images(d,n):
    files=sorted((qa/d).glob('*.png'))
    assert len(files)==n,(d,len(files),n)
    for p in files:
        with p.open('rb') as f:
            h=f.read(24)
            assert h[:8]==bytes.fromhex('89504e470d0a1a0a') and struct.unpack('>II',h[16:])==(2560,1440),p
    print('2560x1440',d,len(files))
    return len(files)
def checklog(p,test,api):
    t=read(f'{p}-{test}-{api}.log')
    assert re.search('Version: +Direct3D '+str(api),t),(p,test,api)
    assert 'failures=0' in t and 'Exception:' not in t and 'Shader error' not in t and '] FAIL' not in t,(p,test,api)
    return t
summary={};captures=0
for prefix,api in [('final11',11),('final12',12)]:
    d='DX'+str(api)
    for label in ('clearance','field','merged'):checklog(prefix,label,api)
    ok(inside(d+'-Field','stride'),324)
    ok(inside(d+'-Field','barriers'),36,'clear valid')
    rail=d+'-Clearance'
    ok(inside(rail,'cases'),25,'clear supported')
    ok(inside(rail,'frames'),1725,'clear')
    sample=[v for v in inside(rail,'sample-rails') if v['attempted']=='True']
    blocked=[v['i']+('p' if v['side']=='1' else 'm') for v in sample if v['vaultCrossed']!='True']
    assert len(sample)==1338 and blocked==['422p','754p','755p','963m']
    assert {r['side'] for r in sample if r['i']=='592' and r['vaultCrossed']=='True'}=={'-1','1'}
    assert all(r['arcFailure'].startswith('protected ground base') for r in sample if r['vaultCrossed']!='True')
    cases={v['id']:v for v in inside(rail,'cases')}
    for identity in blocked:
        c,via=cases[identity],cases['detour'+identity]
        assert c['assisted']=='False' and float(c['finish'])<0 and c['arc'].startswith('protected ground base')
        assert via['assisted']=='True' and float(via['finish'])>1 and via['supported']=='True'
    assert 'retained blocking=1338' in read(f'{prefix}-clearance-{api}.log')
    for suffix,n in (('Field',22),('Clearance',59),('NativeSelector',13)):
        captures+=images(d+'-'+suffix,n)
    vision=d+'-Infield'
    logs=checklog(prefix,'vision',api)
    assert 'PASS local animated avatar' in logs and 'PASS live scoreboard' in logs
    group=defaultdict(list)
    for r in inside(vision,'avatar'):
        assert all(r[k]=='True' for k in ('clear','supported','headClear','viewClear')),r
        group[r['run']].append(r)
    assert len(group)==33 and 'rooted solids 232/232' in logs
    stats=[]
    elevation={}
    for name,run in group.items():
        for j,v in enumerate(run,1):
            assert int(v['frame'])==j and float(v['follow'])>0
            assert .62<float(v['headY'])-float(v['height'])<2.15
        if name.startswith(("lap-","pace-")):
            ys=[float(r['height']) for r in run]
            elevation[name]=round(max(ys)-min(ys),3)
        rise=max(abs(float(a['height'])-float(b['height'])) for a,b in zip(run[1:],run))
        assert rise<.244
        steps={int(r['leg']) for r in run}
        assert steps==set(range(1,max(steps)+1))
        assert 'PASS avatar '+name+' '+str(max(steps))+'/'+str(max(steps))+' ' in logs
        stats.append((name,len(steps),len(run),float(run[-1]['distance']),round(rise,4),max(float(r['speed']) for r in run)))
        for a,b in zip(run,run[1:]):
            assert math.hypot(float(b['u'])-float(a['u']),float(b['n'])-float(a['n']))<(.206 if name.startswith("pace-") else .12),(a,b)
        assert math.hypot(*[float(run[0][k])-float(run[-1][k]) for k in ('u','n')])<.21,name
    threshold={'lap-inner':1680,'lap-outer':2070,'lap-dirt':1510}
    assert all(float(group[n][-1]['distance'])>m for n,m in threshold.items())
    for name,minimum in threshold.items():
        fast=group[name.replace("lap-","pace-")]
        assert float(fast[-1]["distance"])>minimum and max(float(x["speed"]) for x in fast)>10
    with (qa/(d+'-infield-routes.csv')).open('w',newline='',encoding='utf-8-sig') as f:
        w=csv.writer(f);w.writerow(['route','legs','frames','distance','largest_step_csv','peak_speed']);w.writerows(stats)
    for key in threshold:
        assert 'PASS split readback '+key in logs
    paths=inside(vision,'stride')
    ok(paths,648,'ok snap')
    assert len({(r['route'],r['stride'],r['scale']) for r in paths})==len(paths)
    selected=inside(vision,'selector')
    ok(selected,4,'ok snap')
    assert {r['route'] for r in selected}=={'2000-lap-inner','2600-lap-outer','3200-lap-inner','3200-lap-outer'}
    assert all(int(v['overlaps'])==int(v['unsupported'])==0 for v in paths+selected)
    hits=inside(vision,'contacts')
    ok(hits,2036,'ok hit clear snap')
    press=inside(vision,'push')
    ok(press,509,'ok clear supported snap headClear viewClear')
    assert {v['case'] for v in press}=={v['case'] for v in hits}
    assert max(float(v['drift']) for v in press)<.025
    roots=inside(vision,'roots')
    ok(roots,232)
    assert all(v['snap']==v['clear']==v['radialStops']=='4' for v in roots)
    ramp=[float(r['gain']) for r in inside(vision,'threshold')]
    assert len(ramp)==211 and max(abs(a-b)for a,b in zip(ramp,ramp[1:]))<.015

    assert all(s in logs for s in ('HSW1 lanes bound to 4','Meadow triangles=570','infield trunks=111','onGround=96',
            'PASS bookmark 21','PASS bookmark 22','PASS bookmark 23','spans=1317 unique=1308 duplicates=9'))
    assert 'sleeves=1267 bends=655 cappedEnds=82' in logs
    assert logs.count('occupied=True collider=base03 clipped shrubs')==2
    assert all(sum(a['case'].startswith(label) for a in press)==n for label,n in
            [('rail-',96),('brush-',54),('root-',232),('timber-',111)])
    timber=inside(vision,'timber')
    assert len(timber)==444 and len({t['tree'] for t in timber})==111
    closed=[a for a in timber if a['snap']!='True']
    assert len(closed)==2 and all(a['solid']=="Hanshin building shell" and a['alternate']=="True" for a in closed),closed
    ok([a for a in timber if a['snap']=='True'],442,'ok clear contact')
    lanes=inside(vision,'lanes')
    ok(lanes,12,'snap ok')
    assert all(int(r['overlaps'])==int(r['unsupported'])==0 and float(r['travel'])>1490 for r in lanes)
    flight=inside(vision,'flight')
    ok(flight,len(flight),'body head view')
    leaps=inside(vision,'jumps')
    ok(leaps,12)
    assert {(int(a['id']),int(a['sign'])) for a in leaps}==({(n,1) for n in range(1,10)}|{(n,-1) for n in (4,7,8)})
    for v in leaps:
        assert int(v['bodyHits'])==int(v['headHits'])==int(v['cuts'])==0
        assert float(v['peak'])>1.8 and float(v['landing'])>3.5 and float(v['end'])>8
    face=inside(vision,'face')
    assert len(face)==16 and all(a['indoors']==a['expected'] for a in face)
    captureSet=sorted(p.name for p in (qa/vision).glob('*.png'))
    assert len(captureSet)==144
    assert all(name+'.png' in captureSet for name in ['11-full','timber','pool','meadow','lashing','rail-01',
        'inner-macro','outer-macro','dirt-macro','time-lap-outer','flight-2-1','travel-23'])
    captures+=images(vision,len(captureSet))
    summary[vision]=dict(runs=len(group),elevationRangeM=elevation,legs=sum(r[1] for r in stats),maxStep=max(r[4] for r in stats),
        samples=sum(r[2] for r in stats),distance=round(sum(r[3] for r in stats),3),
        presses=len(press),maxDrift=max(float(v['drift']) for v in press),laneChecks=len(lanes),
        trees=len(roots),oldTrunks=111,oldTrunkStops=442,occluded=closed,
        jumps=len(leaps),jumpFrames=len(flight),headHits=0,bodyHits=0,cameraHits=0,unsupported=0)
    print(vision,summary[vision])
# The two APIs must cover the same routes and contacts. Keep the source files, too.
identical=0
for section in ('Infield','Field','Clearance'):
    left,right=(qa/(d+'-'+section) for d in ('DX11','DX12'))
    data=sorted(left.glob('*.csv'))
    assert [f.name for f in data]==sorted(f.name for f in right.glob('*.csv'))
    for f in data:
        assert f.read_bytes()==(right/f.name).read_bytes(),f
        identical+=1

summary['identicalCsvPairs']=identical
assert sorted(p.name for p in (qa/'DX11-Infield').glob('*.png'))==captureSet
def performance(folder,log,report):
    perf=defaultdict(list)
    extra=defaultdict(list)
    t=read(log)
    assert 'display=2560x1440 gfx=Direct3D11' in t and '[VenuePerf] failures=0' in t
    assert 'Exception:' not in t and 'Shader error' not in t and 'target=60' in t
    # Exclude optional 2x and 8x stress passes from the measurements at user settings.
    aa=re.search(r'originalURPMSAA=(\d+)',t).group(1)
    for r in inside(folder,'current-2560x1440'):
        if r['samples']==aa:perf[r['scene']].append(float(r['ms']))
        else:extra[(r['scene'],int(r['samples']))].append(float(r['ms']))
    assert len(perf)==25 and all(len(v)>100 for v in perf.values())
    def metric(name,ms):
        n=len(ms);tail=max(1,n//100);ms.sort()
        return [name,n,round(1000*n/sum(ms),2),round(1000*tail/sum(ms[-tail:]),2),ms[math.ceil(.99*n)-1],max(ms)]
    metrics=[metric(name,ms) for name,ms in perf.items()]
    with (qa/'Antialiasing.csv').open('w',newline='',encoding='utf-8-sig') as f:
        w=csv.writer(f)
        w.writerow(('scene','msaa','frames','average','low1','p99','max'))
        for name in ('turf-follow','upper-pan'):
            for k in sorted({int(aa),2,8}):
                ms=perf[name] if k==int(aa) else extra[name,k]
                assert len(ms)>100
                w.writerow([name,k]+metric(name,ms)[1:])
    with (qa/report).open('w',newline='',encoding='utf-8-sig') as f:
        w=csv.writer(f);w.writerow(('scene','frames','average','low1','p99','max'));w.writerows(metrics)
    print(report,metrics[-4:])
    return int(aa)
captures+=images('RealtimePerf',25)
aa=performance('RealtimePerf','qhd-perf-11.log','Timings.csv')

geom=json.loads(read('reopen.json'))
field={k:v for k,v in geom.items() if k.startswith('06 Infield')}
assert len(geom)==277 and len(field)==70 and not any(v[2] for v in geom.values())
assert not rows('bind-seams.csv')
prior=rows('ExistingGeometry.csv')
assert len(prior)==207 and len({v['section'] for v in prior})==207
assert all(p['match']=='True' and p['original']==p['new'] and len(p['new'])==64 and p['section'] in geom for p in prior)
assert not (set(field) & {p['section'] for p in prior})
bindings=rows('Bindings.csv')
assert len(bindings)==28 and all(int(v['outside'])==0 and float(v['maxmm'])<14.1 for v in bindings)
grass=rows('Grounded.csv')
boards=rows('SignFaces.csv')
assert len(grass)==602 and all(float(g['buried_mm'])>0 for g in grass)
assert len(boards)==9 and all(2.35<float(b['min_mm'])<=float(b['max_mm'])<2.65 for b in boards)
# Preserve the generic report. Assess floating islands in the context of their
# parent groups and ground, which are separate objects in the distance tiers.
flags=defaultdict(int)
failed=generic=0
reports=sorted(qa.glob('blender-qa-*.json'))
assert len(reports)==70
for fp in reports:
    item=json.loads(fp.read_text(encoding='utf-8'))
    failed+=int(not item['pass'])
    generic+=len(item['zfighting'])
    for v in item['floating']:
        name=v['object']
        k=int(v['island_verts'])
        if k==5 and (name.endswith('spring tips') or 'canopy and seed heads' in name):tag='leaves'
        elif k==10 and 'fasteners and wattle' in name:tag='cane tips'
        elif k==26 and 'copse' in name:tag='root mats'
        elif k in (49,55,70) and name.endswith(('brush','bamboo')):tag='digits'
        else:raise AssertionError(v)
        flags[tag]+=1
summary['blenderChecks']=dict(genericFailedGroups=failed,genericCoplanarReports=generic,
    genericDetached=flags,soilSamples=len(grass),shallowestRootMm=min(float(g['buried_mm']) for g in grass),
    digitGroups=len(boards))
summary['geometry']=dict(chunks=len(geom),unchanged=len(prior),infield=len(field),triangles=sum(v[1] for v in field.values()),
    bindings=sum(int(b['items']) for b in bindings),zeroArea=0,
    sha256=hashlib.sha256((qa/'HanshinNigawa.bytes').read_bytes()).hexdigest())
asset=Path(__file__).resolve().parents[1]/'Assets/Resources/HanshinNigawa.bytes'
if asset.exists():assert hashlib.sha256(asset.read_bytes()).hexdigest()==summary['geometry']['sha256']
summary['captures']=captures
summary['msaa']=int(aa)
(qa/'Verified.json').write_text(json.dumps(summary,indent=2),encoding='utf8')
print('Verified',captures,'original captures in QHD and both graphics APIs')
