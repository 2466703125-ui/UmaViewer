"""Build only options used by this snapshot of the race database."""
import json
import sqlite3
from course_starts import Starts

special = ['URA决赛','URA预赛','URA半决赛','闪耀巨星巅峰赛','WBC 1','WBC 2','WBC 3','WBC 4',
           'SWBC','顶尖大师赛','梦想庆典 1','梦想庆典 2','梦想庆典 3']
names = {
    10003:['短途跑者锦标赛'],
    10005:['皋月赏','短途跑者锦标赛','有马纪念','希望锦标赛','天皇赏（秋）','日本杯'],
    10006:['','NHK一哩赛','维多利亚一哩赛','橡树大赛','日本德比','安田纪念','天皇赏（秋）','日本杯','皋月赏'],
    10007:['高松宫纪念','日本冠军杯'],
    10008:['天皇赏（春）','秋华赏','菊花赏','伊丽莎白女王杯','一哩冠军赛','宝冢纪念'],
    10009:['大阪杯','樱花赏','宝冢纪念','阪神新手级赛','朝日杯未来锦标赛','天皇赏（春）','一哩冠军赛','伊丽莎白女王杯'],
    10101:['帝王赏','日本沙地德比','JBC女士经典赛','JBC短途赛','JBC经典赛','东京大赏典'],
    10103:['川崎纪念','全日本新手级优骏','JBC经典赛','JBC女士经典赛','JBC短途赛'],
    10104:['柏纪念','JBC经典赛','JBC女士经典赛','JBC短途赛'],
    10105:['南部杯','JBC经典赛','JBC女士经典赛','JBC短途赛'],
    10201:['凯旋门赏','尼尔赏 / 福伊赏']
}

def label(track, surface, gate):
    if gate == 0:
        return '标准门'
    if gate >= 301:
        if surface == 2 and gate >= 305:
            return ['WBC','SWBC','顶尖大师赛','梦想庆典 1','梦想庆典 2','梦想庆典 3'][gate-305]
        if track == 10007 and gate >= 307:
            return special[gate-299]
        return special[gate-301]
    if track == 10006 and surface == 2:
        return ['二月锦标赛','南部杯'][gate-1]
    return names[track][gate-1]

def save(path, obj):
    path.write_text(json.dumps(obj, ensure_ascii=False, indent=2)+'\n', encoding='utf8')

def generate(resources, data, db, local, recipe):
    master = sqlite3.connect((data/'master/master.mdb').as_uri()+'?mode=ro&immutable=1',uri=True)
    out = resources/'CourseWeather'
    out.mkdir(exist_ok=True)
    gates = []
    starts = Starts(master,local)
    for track, surface, gate in master.execute("""
        select distinct race_track_id, ground, goal_gate from race
        join race_course_set on race.course_set=race_course_set.id order by 1,2,3"""):
        part = 1000*(surface+1)+gate
        path = f'3d/env/race/race{track}/race{track}_{1000*(surface+1)}/pfb_env_race{track}_{part}_000'
        try:
            local(path)
        except FileNotFoundError:
            print('Unavailable gate',track,part)
            continue
        gates.append(dict(track=str(track), dirt=surface==2, title=label(track,surface,gate), path=path,
                          **starts.resolve(track,surface,gate)))
    save(resources/'CourseGates.json',dict(items=gates))
    print(len(gates),'gates',sum(len(g['routes']) for g in gates),'starts')
    for effect in ['rain','snow']:
        local(f'3d/effect/env/pfb_eff_env_{effect}_01_3d')
    for cid in sorted(set(g['track'] for g in gates)):
        day = resources/'SapporoDay.json' if cid=='10001' else resources/'CourseDay'/(cid+'.json')
        trees = json.loads(day.read_text()).get('distantTrees')
        for code in ['122','132','442']:
            spec = recipe(cid,code)
            if trees:
                spec['distantTrees'] = trees
            save(out/f'{cid}_{code}.json',spec)
        print(cid,'ok')
