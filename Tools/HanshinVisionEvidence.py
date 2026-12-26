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
def no_stale(front,p,api):
    directory=qa/front
    earliest=(qa/'loam-build.log').stat().st_mtime-2
    latest=(qa/f'{p}-front-{api}.log').stat().st_mtime+2
    assert (directory/'grade.bin').stat().st_size==1361*341*8
    for file in directory.iterdir():
        assert earliest<=file.stat().st_mtime<=latest, file
        if api==12:
            previous=qa/'DX11-Front'/file.name
            assert previous.stat().st_mtime<file.stat().st_mtime,file
def checklog(p,test,api):
    t=read(f'{p}-{test}-{api}.log')
    assert re.search('Version: +Direct3D '+str(api),t),(p,test,api)
    assert 'failures=0' in t and 'Exception:' not in t and 'Shader error' not in t and '] FAIL' not in t,(p,test,api)
    return t
summary={};captures=0
for prefix,api in [('loam',11),('shade',12)]:
    d='DX'+str(api)
    wing=d+'-Wings'
    ground=rows(f'GroundCheck-{api}.csv')
    assert len(ground)==30
    assert len({(v['section'],v['file']) for v in ground})==30
    for v in ground:
        name=Path(d+'-'+v['section'])/v['file']
        old=(qa/'GroundPrior'/name).read_bytes()
        assert old==(qa/name).read_bytes(),name
        assert hashlib.sha256(old).hexdigest().upper()==v['priorSHA256']==v['newSHA256']
    summary[d+'-materialRegression']=len(ground)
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
    assert len(sample)==1338 and blocked==['422p','754p','755p','963m']
    assert {r['side'] for r in sample if r['i']=='592' and r['vaultCrossed']=='True'}=={'-1','1'}
    assert all(r['arcFailure'].startswith('protected ground base') for r in sample if r['vaultCrossed']!='True')
    assert 'retained blocking=1338' in read(f'{prefix}-clearance-{api}.log')
    summary[d+'-Rails']=dict(tested=len(sample),protected=blocked,crossed=len(sample)-len(blocked))
    for suffix,n in (('Wings',138),('Levels',46),('Field',22),('Clearance',59)):
        captures+=images(d+'-'+suffix,n)
    summary[d]=dict(main=stats[0],runs=len(group),legs=sum(r[1] for r in stats),
                    samples=sum(r[2] for r in stats),distance=round(sum(r[3] for r in stats),3))
    print(d,summary[d])
    front=d+'-Front'
    logs=checklog(prefix,'front',api)
    assert 'PASS local animated avatar' in logs
    assert 'PASS paths 720/720' in logs and 'PASS avatar stops 29/29' in logs
    group=defaultdict(list)
    for r in inside(front,'avatar'):
        assert all(r[k]=='True' for k in ('clear','supported','headClear','viewClear')),r
        group[r['run']].append(r)
    assert len(group)==31
    stats=[]
    for name,run in group.items():
        for f,v in enumerate(run,1):
            assert int(v['frame'])==f and float(v['follow'])>0
            assert .62<float(v['headY'])-float(v['height'])<2.15
        rise=max(abs(float(a['height'])-float(b['height'])) for a,b in zip(run[1:],run))
        assert rise<.244
        steps={int(r['leg']) for r in run}
        assert steps==set(range(1,max(steps)+1))
        assert 'PASS avatar '+name+' '+str(max(steps))+'/'+str(max(steps))+' ' in logs
        stats.append((name,len(steps),len(run),float(run[-1]['distance']),round(rise,4),max(float(r['speed']) for r in run)))
        for a,b in zip(run,run[1:]):
            assert math.hypot(float(b['u'])-float(a['u']),float(b['n'])-float(a['n']))<.12,(a,b)
    assert stats[0][0]=='circuit' and stats[0][1]==24 and stats[0][3]>1020
    path=group['circuit']
    assert min(float(r['height']) for r in path)<-2.2 and max(float(r['height']) for r in path)>2.76
    assert math.hypot(float(path[-1]['u'])-21,float(path[-1]['n'])-206)<.16
    with (qa/(d+'-front-routes.csv')).open('w',newline='',encoding='utf-8-sig') as f:
        w=csv.writer(f);w.writerow(['route','legs','frames','distance','largest_step_csv','peak_speed']);w.writerows(stats)
    paths=inside(front,'stride')
    ok(paths,720,'ok snap')
    assert all(int(v['overlaps'])==int(v['unsupported'])==0 for v in paths)
    assert len({(r['route'],r['stride'],r['scale']) for r in paths})==len(paths)
    hits=inside(front,'contacts')
    ok(hits,116,'ok hit clear snap')
    press=inside(front,'push')
    ok(press,29,'ok clear supported snap headClear viewClear')
    assert {v['case'] for v in press}=={v['case'] for v in hits}
    assert max(float(v['drift']) for v in press)<.025
    no_stale(front,prefix,api)
    captures+=images(front,125)
    summary[front]=dict(main=stats[0],runs=len(group),legs=sum(r[1] for r in stats),
        samples=sum(r[2] for r in stats),distance=round(sum(r[3] for r in stats),3),
        presses=len(press),maxDrift=max(float(v['drift']) for v in press))
    print(front,summary[front])
    vision=d+'-Vision'
    logs=checklog(prefix,'vision',api)
    assert 'PASS local animated avatar' in logs and 'PASS live scoreboard' in logs
    group=defaultdict(list)
    for r in inside(vision,'avatar'):
        assert all(r[k]=='True' for k in ('clear','supported','headClear','viewClear')),r
        group[r['run']].append(r)
    assert len(group)==17 and 'rooted solids 146/146' in logs
    stats=[]
    for name,run in group.items():
        for j,v in enumerate(run,1):
            assert int(v['frame'])==j and float(v['follow'])>0
            assert .62<float(v['headY'])-float(v['height'])<2.15
        rise=max(abs(float(a['height'])-float(b['height'])) for a,b in zip(run[1:],run))
        assert rise<.244
        steps={int(r['leg']) for r in run}
        assert steps==set(range(1,max(steps)+1))
        assert 'PASS avatar '+name+' '+str(max(steps))+'/'+str(max(steps))+' ' in logs
        stats.append((name,len(steps),len(run),float(run[-1]['distance']),round(rise,4),max(float(r['speed']) for r in run)))
        for a,b in zip(run,run[1:]):
            assert math.hypot(float(b['u'])-float(a['u']),float(b['n'])-float(a['n']))<.12,(a,b)
        assert math.hypot(*[float(run[0][k])-float(run[-1][k]) for k in ('u','n')])<.21,name
    threshold={'lap-inner':1680,'lap-outer':2070,'lap-dirt':1510}
    assert all(float(group[n][-1]['distance'])>m for n,m in threshold.items())
    with (qa/(d+'-vision-routes.csv')).open('w',newline='',encoding='utf-8-sig') as f:
        w=csv.writer(f);w.writerow(['route','legs','frames','distance','largest_step_csv','peak_speed']);w.writerows(stats)
    for key in threshold:
        assert 'PASS split readback '+key in logs
    paths=inside(vision,'stride')
    ok(paths,336,'ok snap')
    assert len({(r['route'],r['stride'],r['scale']) for r in paths})==len(paths)
    selected=inside(vision,'selector')
    ok(selected,4,'ok snap')
    assert {r['route'] for r in selected}=={'2000-lap-inner','2600-lap-outer','3200-lap-inner','3200-lap-outer'}
    assert all(int(v['overlaps'])==int(v['unsupported'])==0 for v in paths+selected)
    hits=inside(vision,'contacts')
    ok(hits,648,'ok hit clear snap')
    press=inside(vision,'push')
    ok(press,162,'ok clear supported snap headClear viewClear')
    assert {v['case'] for v in press}=={v['case'] for v in hits}
    assert max(float(v['drift']) for v in press)<.025
    roots=inside(vision,'roots')
    ok(roots,146)
    assert all(v['snap']==v['clear']==v['radialStops']=='4' for v in roots)
    ramp=[float(r['gain']) for r in inside(vision,'threshold')]
    assert len(ramp)==211 and max(abs(a-b)for a,b in zip(ramp,ramp[1:]))<.015
    assert max(ramp)>.95 and min(ramp)<.73
    face=inside(vision,'face')
    assert len(face)==16
    measured=[]
    for a in face:
        w=int(a['w'])
        name=a['region']
        gain,air=map(float,(a['gain'],a['openGain']))
        assert a['indoors']==a['expected']
        insideLamp=a['indoors']=='True'
        assert abs(gain-(air+.86*(1-air) if insideLamp else air))<.00016,a
        assert (w==0 and int(a['draws'])==0) or (w>0 and int(a['draws'])>0)
        def cheek(folder):
            from PIL import Image,ImageStat
            with Image.open(qa/folder/('face-'+name+str(w)+'.png')) as frame:
                rgb=ImageStat.Stat(frame.crop((1212,813,1240,841))).mean[:3]
            return round(sum(a*b for a,b in zip(rgb,(.2126,.7152,.0722))),1)
        old=cheek('baseline');new=cheek(vision)
        if w==0 or not insideLamp:assert abs(new-old)<2,(name,w,old,new)
        else:assert new-old>18,(name,w,old,new)
        measured.append((name,w,air,gain,old,new))
    with (qa/(d+'-skin.csv')).open('w',newline='',encoding='utf-8-sig') as f:
        w=csv.writer(f);w.writerow(['place','weather','oldGain','newGain','oldY','newY']);w.writerows(measured)
    captures+=images(vision,109)
    assert sum(r[1] for r in stats)==522
    assert sum(r[2] for r in stats)==74703
    summary[vision]=dict(runs=len(group),legs=sum(r[1] for r in stats),maxStep=max(r[4] for r in stats),
        samples=sum(r[2] for r in stats),distance=round(sum(r[3] for r in stats),3),
        presses=len(press),maxDrift=max(float(v['drift']) for v in press),
        trees=len(roots),maxGainStep=max(abs(a-b)for a,b in zip(ramp,ramp[1:])))
    print(vision,summary[vision])
# The two APIs must cover the same routes and contacts. Keep the source files, too.
identical=0
for section in ('Vision','Front','Wings','Field','Clearance','Levels'):
    left,right=(qa/(d+'-'+section) for d in ('DX11','DX12'))
    data=sorted(left.glob('*.csv'))
    assert [f.name for f in data]==sorted(f.name for f in right.glob('*.csv'))
    for f in data:
        assert f.read_bytes()==(right/f.name).read_bytes(),f
        identical+=1
assert identical==28
summary['identicalCsvPairs']=identical
assert (qa/'DX11-Front/grade.bin').read_bytes()==(qa/'DX12-Front/grade.bin').read_bytes()
def performance(folder,log,report):
    perf=defaultdict(list)
    t=read(log)
    assert 'display=2560x1440 gfx=Direct3D11' in t and '[VenuePerf] failures=0' in t
    assert 'Exception:' not in t and 'Shader error' not in t and 'target=60' in t
    # Exclude optional 2x and 8x stress passes from the measurements at user settings.
    aa=re.search(r'originalURPMSAA=(\d+)',t).group(1)
    for r in inside(folder,'current-2560x1440'):
        if r['samples']==aa:perf[r['scene']].append(float(r['ms']))
    assert len(perf)==20 and all(len(v)>100 for v in perf.values())
    metrics=[]
    for name,ms in perf.items():
        n=len(ms);tail=max(1,n//100);ms.sort()
        metrics.append([name,n,round(1000*n/sum(ms),2),round(1000*tail/sum(ms[-tail:]),2),ms[math.ceil(.99*n)-1],max(ms)])
    with (qa/report).open('w',newline='',encoding='utf-8-sig') as f:
        w=csv.writer(f);w.writerow(('scene','frames','average','low1','p99','max'));w.writerows(metrics)
    print(report,metrics[-4:])
    return int(aa)
captures+=images('RealtimePerf',20)
aa=performance('RealtimePerf','qhd-perf-11.log','Timings.csv')
if (qa/'RepeatPerf').is_dir():
    extra=images('RepeatPerf',20)
    assert performance('RepeatPerf','repeat-perf-11.log','RepeatTimings.csv')==aa
    summary['repeatCaptures']=extra
    captures+=extra
geom=json.loads(read('reopen.json'))
assert len(geom)==207 and not any(v[2] for v in geom.values())
assert not any(v['section'].startswith(('04 Forecourt','04 Public stand','04 Vision')) for v in rows('landing-seams.csv'))
fixtures=rows("Fixtures.csv")
assert fixtures and all(v['verified']=='True' for v in fixtures)
summary['fixtures']=len(fixtures)
summary['geometry']=dict(groups=len(geom),triangles=sum(v[1] for v in geom.values()),sha256=hashlib.sha256((qa/'HanshinNigawa.bytes').read_bytes()).hexdigest())
grade=rows('landing-ramp.csv')
assert len(grade)==5 and all(int(r['under'])==0 and int(r['outside'])==0 and float(r['low_mm'])>0 and float(r['high_mm'])<18 for r in grade)
summary['rampSamples']=sum(int(r['samples']) for r in grade)
asset=Path(__file__).resolve().parents[1]/'Assets/Resources/HanshinNigawa.bytes'
if asset.exists():assert hashlib.sha256(asset.read_bytes()).hexdigest()==summary['geometry']['sha256']
summary['captures']=captures
summary['msaa']=int(aa)
(qa/'Verified.json').write_text(json.dumps(summary,indent=2),encoding='utf8')
print('Verified',captures,'original captures in QHD and both graphics APIs')
