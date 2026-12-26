"""Verify the two player runs, compare the original 12 survey directions,
and produce a single traceable before/after table. No engine code is called."""
import sys,csv,math,re,json
from pathlib import Path
qa=Path(sys.argv[1])
def read(p):
    with (qa/p).open('r',encoding='utf-8-sig') as f:return list(csv.DictReader(f))
def log(p):return (qa/p).read_text(encoding='utf8',errors='replace')
def rails(name):
    d=read(name+'-Clearance/sample-rails.csv')
    return {(r['i']+('p' if r['side']=='1' else 'm')):r for r in d if r['attempted']=='True'}
def failed(t):return [k for k,v in t.items() if v['vaultCrossed']!='True']
def cases(name):return {v['id']:v for v in read(name+'-Clearance/cases.csv')}
def safe(t):return all(v["clear"]=='True' and v['supported']=='True' for v in t)
old=rails('initial');initial=cases('initial');before=failed(old)
hard=['422p','754p','755p','963m']
assert len(old)==1336 and len(before)==12
for label,api in [('qhd','11'),('qhd12','12')][:2 if '--all' in sys.argv else 1]:
    sample=rails(label);tab=cases(label)
    assert sample.keys()==old.keys() and failed(sample)==hard
    assert len(tab)==25 and safe(tab.values())
    assert set(tab)==set(before+['detour'+k for k in hard]+['slope']+['r'+u+side for u in ['62','116','222','275'] for side in ['up','down']])
    assert len(read(label+'-Clearance/frames.csv'))==1725
    assert all(v['clear']=='True' for v in read(label+'-Clearance/frames.csv'))
    print(api,'original failed',len(before),'blocked by structures',failed(sample))
    assert all(math.dist([float(o[t]) for t in ('x','y','z')],[float(sample[k][t]) for t in ('x','y','z')])<.004 for k,o in old.items())
    output=[]
    for k in before:
        v=tab[k];a=tab.get('detour'+k)
        assert v['jump']=='True' and int(v['airFrames'])>0
        assert float(v['landing'])<-.1 if a else float(v['landing'])>.40
        if a:
            assert float(a['landing'])>.4
            offset=math.hypot(float(v['x'])-float(a['x']),float(v['z'])-float(a['z']))
        output.append([k,v['x'],v['y'],v['z'],initial[k]['landing'],v['landing'],v['finish'],
                       v['clear'],v['supported'],round(offset,3) if a else '',a['landing'] if a else '',sample[k]['arcFailure']])
    with (qa/('QHD-RailDelta-DX'+api+'.csv')).open('w',newline='',encoding='utf-8-sig') as f:
        w=csv.writer(f);w.writerow(['id','x','railY','z','initialLanding','landing','finish','clear','supported','alongRailMetres','alternativeLanding','contact'])
        w.writerows(output)
    route=read(label+'-Levels/avatar.csv')
    assert safe(route) and {int(v['leg']) for v in route}==set(range(1,42))
    peak=max(abs(float(v['height'])-float(u['height'])) for v,u in zip(route[1:],route))
    assert peak<.244 and float(route[-1]['distance'])>689
    for kind,num in [('stride',360),('fixtures',32)]:
        rows=read(label+'-Levels/'+kind+'.csv')
        assert len(rows)==num and all(v['ok']=='True' for v in rows),(kind,[v for v in rows if v['ok']!='True'][:2])
    print('route',len(route),route[-1]['distance'],peak,'heights',min(float(v['height']) for v in route),max(float(v['height']) for v in route))
    for group in ['levels','clearance']:
        src=log(label+'-'+group+'-'+api+'.log')
        assert 'failures=0' in src and 'Exception:' not in src and 'Shader error' not in src
        assert re.search('Version: +Direct3D '+api,src)
steps=read('venue-Architecture/after-local-steps.csv')
def step(v):
    return v['valid']=='True' and abs(float(v['travel'])-float(v['target']))<.003 and v['clear']=='True' and abs(float(v['offaxis']))<.003
assert len(steps)==105 and all(step(d) for d in steps)
assert sum(v['name']=='seat-rake' for v in steps)==21
for kind,num,col in [('stride',324,'ok'),('barriers',36,'clear')]:
    rows=read('qhd-Field/'+kind+'.csv')
    assert len(rows)==num and all(v[col]=='True' for v in rows)
print('legacy 105 + 324 + 36 passed')
reopen=json.loads(log('reopen.json'))
assert len(reopen)==84 and not any(v[2] for v in reopen.values())
assert not any(v['section'].startswith('04 Public stand') for v in read('venue-contacts.csv'))
assert all(v['same_paint']=='True' for v in read('venue-contacts.csv'))
print('triangles total and stand',sum(v[1] for v in reopen.values()),sum(v[1] for k,v in reopen.items() if k.startswith('04 Public stand')))
if '--all' in sys.argv:
    for name in ['merged-11','seams-11','studio-11','dxr-12','dxr-11','run-11']:
        raw=log('venue-'+name+'.log')
        assert 'failures=0' in raw and 'Exception:' not in raw and 'Shader error' not in raw and '] FAIL' not in raw, name
    print('Selector, runner, seams, weather, DXR and fallback verified.')
# Confirm each newly captured image from its own PNG IHDR.
import struct
folders=['qhd-Levels','qhd-Clearance','qhd-Field','qhd-RealtimePerf']
if '--all' in sys.argv:folders+=['qhd12-Levels','qhd12-Clearance']
for folder in folders:
    frames=list((qa/folder).glob('*.png'))
    expect={'Levels':37,'Field':22,'Clearance':59,'RealtimePerf':9}
    assert len(frames)==expect[folder.split('-')[-1]],(folder,len(frames))
    for img in frames:
        with img.open('rb') as f:
            h=f.read(24)
            assert h[:8]==bytes.fromhex('89504e470d0a1a0a') and struct.unpack('>II',h[16:])==(2560,1440),img
    print('2560 x 1440',folder,len(frames))
for name in ['entry-native-11','entry-native-12','entry-hanshin-11','field-11']:
    text=log('qhd-'+name+'.log')
    assert 'failures=0' in text and 'Exception:' not in text and 'Shader error' not in text,name
assert 'display=2560x1440' in log('qhd-perf-11.log') and 'failures=0' in log('qhd-perf-11.log')
print('OK')
