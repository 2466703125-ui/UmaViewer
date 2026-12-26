"""Read two Player runs, invoke independent route auditors, write the comparison."""
from pathlib import Path
import sys, hashlib, json, subprocess, csv, math, re
from statistics import mean

src=Path(__file__).resolve().parents[1]
root=src.parent/'Course-Test'/'Chukyo'
skill=Path.home()/'.codex'/'skills'/'umaviewer-racecourse'/'scripts'
version=sys.argv[1] if len(sys.argv)>1 else '3'
plans=src/'Assets'/'Resources'/'Chukyo'
report={}
def need(ok,why):
    if not ok: raise ValueError(why)
def read(p):
    with p.open(encoding='utf-8-sig') as f: return list(csv.DictReader(f))
def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()
def tag(key,api):
    return f'{key}{version}d{api}'
def folder(key,api):
    return root/tag(key,api)
def audit(tool,*args):
    p=subprocess.run([sys.executable,'-B','-X','utf8',tool,*args],capture_output=True)
    if p.returncode:
        raise RuntimeError(p.stderr.decode('utf8','replace')[-1000:]+p.stdout.decode('utf8','replace')[-1000:])
    return json.loads(p.stdout.decode('utf-8-sig'))
def verify():
    for case in ['Park','Through','Stands','Tracks','Jumps','Select','Perf']:
        for api in (12,11):
            log=(root/(tag(case,api)+f'-{api}.log')).read_text(encoding='utf-8-sig',errors='replace')
            need('Finish faults=0' in log and 'Exception:' not in log and ' FAIL ' not in log,case+str(api))
            setup=next(x for x in log.splitlines() if '[ChukyoQA] course=' in x)
            need('2560x1440' in setup and 'Direct3D'+str(api) in setup and 'scale=1.000' in setup,setup)
            if case=='Select':
                need('OK UI hit test misses=0' in log and 'OK re-entered course has working motion' in log,case)
                need(re.findall(r'OK selector (\d+)',log)==['10006','10007','10009','10001','10007'],case)
            elif case=='Perf':
                need('batch=False' in setup,setup)
                raw=read(folder(case,api)/'milliseconds.csv')
                perf=report[f'DX{api}']={'setup':setup,'sites':{}}
                for spot in ('0','5','22'):
                    rr=[r for r in raw if r['spot']==spot]
                    ms=sorted(float(r['ms']) for r in rr)
                    need(len(ms)==480 and ms[0]>0,'Missing timings')
                    xz=lambda r:(float(r['x']),float(r['z']))
                    moved=math.dist(xz(rr[0]),xz(rr[-1]))
                    need(spot!='0' or moved>.4,'Stationary walker')
                    perf['sites'][spot]=dict(seconds=round(sum(ms)/1000,2),fps=round(1000/mean(ms),2),
                        p99_ms=round(ms[math.ceil(len(ms)*.99)-1],2),
                        slow_fps=round(1000/mean(ms[-math.ceil(len(ms)*.01):]),2),moved_m=round(moved,3))
            else:
                need('animated=True' in log,'Missing animated runner '+case)
    for case,plan,stations in [('Park',plans/'Links',5),('Through',root/'Stand'/'Through',0),('Stands',plans/'Stand',4)]:
        probes=['--probes',str(stations)] if stations else []
        report[case]=audit(skill/'audit_links.py',plan/'links.csv',folder(case,12),'--peer',folder(case,11),*probes)
    report['Laps']=audit(skill/'audit_laps.py',root/'Track'/'lap-profile.json',folder('Tracks',12)/'avatar.csv','--peer',folder('Tracks',11)/'avatar.csv')
    for api in (12,11):
        report[f'Controls{api}']=audit(src/'Tools'/'ChukyoChecks.py',root/'Track','--branches',folder('Tracks',api),
                                       '--jumps',folder('Jumps',api),'--controls',folder('Jumps',api))
        stops=read(folder('Stands',api)/'stops.csv')
        need(len(stops)==23 and all(r['mask']=='0' and r['placed']=='True' for r in stops),'Bad stop')
    report['equal']={}
    for case,files in [('Tracks','avatar routes'),('Jumps','flight jumps control-flight jump-controls'),('Stands','stops')]:
        for file in files.split():
            a,b=(digest(folder(case,api)/(file+'.csv')) for api in (12,11))
            report['equal'][file]=a==b
    need(all(report['equal'].values()), 'DX11/DX12 record mismatch: '+str(report['equal']))
    rows={k:read(folder(k,12)/'routes.csv') for k in ['Park','Through','Stands','Tracks']}
    report['counts']={k:dict(runs=len(rr),steps=sum(int(r['steps']) for r in rr),
        meters=round(sum(float(r['distance']) for r in rr),3),max_gap=round(max(float(r['endGap']) for r in rr),5),
        bad=sum(int(r['bad']) for r in rr),stall=max(int(r['stalled']) for r in rr)) for k,rr in rows.items()}
    need(all(r['ok']=='True' for rr in rows.values() for r in rr),'Player route failure')
    print(json.dumps({k:report[k] for k in ['DX12','DX11','counts','equal']},ensure_ascii=False,indent=2))
    (root/f'audit-{version}.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf8')

if __name__=='__main__':
    verify()
