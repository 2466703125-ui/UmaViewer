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
for prefix,api in [('row',11),('dual',12)]:
    d='DX'+str(api)
    wing=d+'-Wings'
    group=defaultdict(list)
    check=checklog(prefix,'wings',api)
    for label in ('levels','clearance','field','merged'):checklog(prefix,label,api)
    for r in inside(wing,'avatar'):
        assert all(r[k]=='True' for k in ('clear','supported','headClear','viewClear')),r
        group[r['run']].append(r)
    assert len(group)==38 and 'PASS local animated avatar' in check
    stats=[]
    for name,run in group.items():
        for f,v in enumerate(run,1):
            assert int(v['frame'])==f and float(v['follow'])>0
            assert .62<float(v['headY'])-float(v['height'])<2.15
        rise=max(abs(float(a['height'])-float(b['height'])) for a,b in zip(run[1:],run))
        assert rise<.244
        steps={int(r['leg']) for r in run}
        assert steps==set(range(1,max(steps)+1))
        assert 'PASS avatar '+name+' '+str(max(steps))+'/'+str(max(steps))+' ' in check
        stats.append((name,len(steps),len(run),float(run[-1]['distance']),round(rise,4),max(float(r['speed']) for r in run)))
    main=group['circuit']
    assert stats[0][1]==179 and stats[0][3]>4410
    for a,b in zip(main,main[1:]):
        dx=float(b['u'])-float(a['u']);dz=float(b['n'])-float(a['n'])
        assert dx*dx+dz*dz<.12**2,(a,b)
    for key in ('u','n','height','distance'):
        assert all(abs(float(r[key]))<10000 for r in main)
    for h in (0,5.55,9.26,14.79,20.32,25.85):
        for u in (71.06,307.32):
            assert any(abs(float(r['u'])-u)<.15 and abs(float(r['height'])-h)<.1 and float(r['n'])>246.65 for r in main),(h,u)
    with (qa/(d+'-routes.csv')).open('w',newline='',encoding='utf-8-sig') as f:
        w=csv.writer(f);w.writerow(['route','legs','frames','distance','largest_step_csv','peak_speed']);w.writerows(stats)
    paths=inside(wing,'stride')
    ok(paths,1560)
    assert len({(r['route'],r['stride'],r['scale']) for r in paths})==len(paths)
    ok(inside(wing,'contacts'),344,'ok hit clear snap')
    press=inside(wing,'push')
    ok(press,86,'ok clear supported snap headClear viewClear')
    assert sum(v['case'].endswith(('-L','-R')) for v in press)==24
    assert max(float(v['drift']) for v in press)<.025
    for which,n in [('stride',360),('fixtures',32)]:ok(inside(d+'-Levels',which),n)
    ok(inside(d+'-Levels','avatar'),8208,'clear supported')
    ok(inside(d+'-Field','stride'),324)
    ok(inside(d+'-Field','barriers'),36,'clear valid')
    rail=d+'-Clearance'
    ok(inside(rail,'cases'),25,'clear supported')
    ok(inside(rail,'frames'),1725,'clear')
    sample=[v for v in inside(rail,'sample-rails') if v['attempted']=='True']
    blocked=[v['i']+('p' if v['side']=='1' else 'm') for v in sample if v['vaultCrossed']!='True']
    assert len(sample)==1336 and blocked==['422p','754p','755p','963m']
    assert 'retained blocking=1336' in read(f'{prefix}-clearance-{api}.log')
    for suffix,n in (('Wings',132),('Levels',40),('Field',22),('Clearance',59)):
        captures+=images(d+'-'+suffix,n)
    summary[d]=dict(main=stats[0],runs=len(group),legs=sum(r[1] for r in stats),
                    samples=sum(r[2] for r in stats),distance=round(sum(r[3] for r in stats),3))
    print(d,summary[d])
# The two APIs must cover the same routes and contacts. Keep the source files, too.
identical=0
for section in ('Wings','Field','Clearance','Levels'):
    left,right=(qa/(d+'-'+section) for d in ('DX11','DX12'))
    data=sorted(left.glob('*.csv'))
    assert [f.name for f in data]==sorted(f.name for f in right.glob('*.csv'))
    for f in data:
        assert f.read_bytes()==(right/f.name).read_bytes(),f
        identical+=1
assert identical==16
summary['identicalCsvPairs']=identical
def performance(folder,log,report):
    perf=defaultdict(list)
    t=read(log)
    assert 'display=2560x1440 gfx=Direct3D11' in t and '[VenuePerf] failures=0' in t
    assert 'Exception:' not in t and 'Shader error' not in t and 'target=60' in t
    # Exclude optional 2x and 8x stress passes from the measurements at user settings.
    aa=re.search(r'originalURPMSAA=(\d+)',t).group(1)
    for r in inside(folder,'current-2560x1440'):
        if r['samples']==aa:perf[r['scene']].append(float(r['ms']))
    assert len(perf)==13 and all(len(v)>100 for v in perf.values())
    metrics=[]
    for name,ms in perf.items():
        n=len(ms);tail=max(1,n//100);ms.sort()
        metrics.append([name,n,round(1000*n/sum(ms),2),round(1000*tail/sum(ms[-tail:]),2),ms[math.ceil(.99*n)-1],max(ms)])
    with (qa/report).open('w',newline='',encoding='utf-8-sig') as f:
        w=csv.writer(f);w.writerow(('scene','frames','average','low1','p99','max'));w.writerows(metrics)
    print(report,metrics[-4:])
    return int(aa)
captures+=images('RealtimePerf',13)
aa=performance('RealtimePerf','qhd-perf-11.log','Timings.csv')
if (qa/'RepeatPerf').is_dir():
    extra=images('RepeatPerf',13)
    assert performance('RepeatPerf','repeat-perf-11.log','RepeatTimings.csv')==aa
    summary['repeatCaptures']=extra
    captures+=extra
geom=json.loads(read('reopen.json'))
assert len(geom)==138 and not any(v[2] for v in geom.values())
assert not any(v['section'].startswith('04 Public stand') for v in rows('row-seams.csv'))
summary['geometry']=dict(groups=len(geom),triangles=sum(v[1] for v in geom.values()),sha256=hashlib.sha256((qa/'HanshinNigawa.bytes').read_bytes()).hexdigest())
summary['captures']=captures
summary['msaa']=int(aa)
(qa/'Verified.json').write_text(json.dumps(summary,indent=2),encoding='utf8')
print('Verified',captures,'original captures in QHD and both graphics APIs')
