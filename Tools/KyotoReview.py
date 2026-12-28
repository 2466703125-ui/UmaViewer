"""Offline report for the shipped Kyoto integration tests. Python 3.10+ and Pillow."""
import argparse
from collections import defaultdict
import csv
from html import escape
from itertools import groupby
import json
import math
from pathlib import Path
import re
from statistics import median, quantiles

from PIL import Image


def require(ok, detail):
    if not ok:
        raise ValueError(detail)


def records(path):
    with path.open(encoding='utf-8-sig', newline='') as f:
        yield from csv.DictReader(f)


def load_targets(q):
    targets = {}
    for prefix in ('Track/routes', 'Gate/routes', 'Stand/routes', 'Park/routes', 'Horse/routes',
                   'Plaza/routes', 'Apron/routes', 'Rails/routes', 'Track/starts', 'Track/official', 'Track/groves'):
        incoming = defaultdict(list)
        for row in records(q / (prefix + '.csv')):
            incoming[row['run']].append(tuple(float(row[k]) for k in 'xyz'))
        require(incoming and not incoming.keys() & targets.keys(), prefix)
        for name, line in incoming.items():
            targets[name] = line
            if prefix == 'Track/routes':
                targets[name.replace('lap-', 'pace-')] = line
            if prefix == 'Track/groves' or (not prefix.startswith(('Horse/', 'Track/'))
                                            and math.dist(line[0], line[-1]) > .65):
                targets['back-' + name] = line[::-1]
    return targets


def check_routes(d, targets):
    table = list(records(d / 'routes.csv'))
    stat = {r['run']: r for r in table}
    require(len(table) == len(stat) == 101 and stat.keys() == targets.keys(), 'test roster')
    pending = set(targets)
    paths = {}
    for run, samples in groupby(records(d / 'avatar.csv'), lambda r: r['run']):
        pending.remove(run)
        line, report = targets[run], stat[run]
        require(report['ok'] == 'True' and int(report['legs']) == int(report['expected']) == len(line)-1
                and all(report[k] == '0' for k in ('head', 'view', 'body')), run)
        total = rise = peak = last_dist = 0.
        previous, leg = None, 1
        trace = []
        for i, r in enumerate(samples, 1):
            pos = float(r['u']), float(r['height']), float(r['n'])
            current = int(r['leg'])
            require(int(r['frame']) == i and leg <= current <= min(leg+1, len(line)-1), (run, i, current))
            require(all(r[k] == 'True' for k in ('supported', 'clear', 'headClear', 'viewClear')), (run, i, 'contact'))
            require(all(map(math.isfinite, pos)) and math.isfinite(float(r['headY']))
                    and float(r['follow']) > 0, (run, i, 'invalid pose'))
            if previous is None:
                require(math.dist(pos, line[0]) < .48 and current == 1, (run, pos, line[0]))
                previous = pos
            if current != leg:
                require(math.dist(previous, line[leg]) < .48, (run, leg, previous, line[leg]))
            step = math.hypot(pos[0]-previous[0], pos[2]-previous[2])
            total += step
            rise = max(rise, abs(pos[1]-previous[1]))
            peak = max(peak, step)
            dist = float(r['distance'])
            # Mono formats large single-precision map coordinates to ~0.1 mm resolution.
            require(step <= .46 and rise < .245 and abs(step-float(r['speed'])/60) < .00025
                    and abs(dist-last_dist-step) < .00025, (run, i, step, rise, dist-last_dist))
            if i % 35 == 1:
                trace.append([round(pos[0], 2), round(-pos[2], 2)])
            previous, leg, last_dist = pos, current, dist
        gap = math.dist(previous, line[-1])
        require(leg == len(line)-1 and i == int(report['steps']) and gap < .10
                and abs(gap-float(report['endGap'])) < .001 and abs(total-float(report['distance'])) < .02
                and abs(rise-float(report['rise'])) < .001, (run, i, gap, total, report))
        report['maxStep'] = round(peak, 5)
        trace.append([round(previous[0], 2), round(-previous[2], 2)])
        paths[run] = trace
    require(not pending, pending)
    laps = json.loads((d / 'laps.json').read_text(encoding='utf-8-sig'))
    require(laps['ok'] and set(laps['routes']) == {k for k in stat if k.startswith(('lap-', 'pace-', 'measure-'))}, 'laps')
    for k, v in laps['routes'].items():
        require(int(stat[k]['steps']) == v['frames'] and abs(float(stat[k]['distance']) - v['measured_m']) < .02, k)
    return stat, paths


def check_obstacles(d, angle):
    ids = set(range(1, 9))
    for name in ('stops-hurdles', 'jumps'):
        rows = list(records(d / (name + '.csv')))
        require(len(rows) == 8 and {int(r['id']) for r in rows} == ids, (d, name))
        for r in rows:
            require(r['ok'] == 'True', r)
            if name == 'jumps':
                require(float(r['takeoff']) < 0 < float(r['landing']) < float(r['end'])
                        and all(r[k] == '0' for k in ('bodyHits', 'headHits', 'cuts')), r)
            else:
                require(float(r['angle_deg']) == angle and float(r['drift']) < .025
                        and float(r['endpoint']) < -.24 and r['first'].startswith('Kyoto ')
                        and all(r[k] == 'True' for k in ('body', 'head', 'view')), r)
    for key, stream in groupby(records(d / 'flight.csv'), lambda r: int(r['id'])):
        ids.remove(key)
        frames = list(stream)
        check_frames(frames)
        require(any(float(r['air']) > 1 and abs(float(r['progress'])) < .25 for r in frames)
                and frames[-1]['airborne'] == 'False' and float(frames[-1]['progress']) > 5, (d, key))
    require(not ids, ids)
    for name in ('bank', 'bank-reverse'):
        frames = list(records(d / (name + '.csv')))
        check_frames(frames)
        require(float(frames[0]['progress']) < -20 and float(frames[-1]['progress']) >= 17.9
                and float(frames[-1]['air']) == 0 and any(abs(float(r['progress'])) < 3
                and float(r['air']) == 0 and float(r['height']) > float(frames[0]['height'])+.6 for r in frames), name)


def check_frames(frames):
    for i, r in enumerate(frames):
        require(int(r['frame']) == i and all(r[k] == 'True' for k in ('body', 'head', 'view')), r)


def performance(q, tag):
    sample = defaultdict(list)
    log = (q / (tag + '-12.log')).read_text(encoding='utf8', errors='replace')
    require('[KyotoBench] window=2560x1440 vSync=0 limit=60' in log, tag)
    for r in records(q / tag / 'milliseconds.csv'):
        values = sample[int(r['leg'])]
        require(int(r['frame']) == len(values) and 0 < float(r['ms']) < 10000, r)
        values.append(float(r['ms']))
    require(set(sample) == {0, 6, 9, 18, 22} and all(len(t) == 480 for t in sample.values()), tag)
    ms = sum(sample.values(), [])
    return {'frames': len(ms), 'medianMs': round(median(ms), 3),
            'p95Ms': round(quantiles(ms, n=100, method='inclusive')[94], 3)}


def inspect(q, a):
    d = q / a.base
    tag_angles = [(a.base, 0), (a.reverse, 180), (a.left, 9), (a.right, -9)]
    for tag, angle in tag_angles:
        log = (q / (tag + '-12.log')).read_text(encoding='utf8', errors='replace')
        for line in ('[KyotoQA] 2560x1440 Direct3D12', '[KyotoQA] OK animated local avatar',
                     '[KyotoQA] Finish faults=0'):
            require(line in log and '[KyotoIssue]' not in log and 'Exception:' not in log, (tag, line))
        check_obstacles(q / tag, angle)
    select = (q / (a.selector + '-12.log')).read_text(encoding='utf8', errors='replace')
    for item in ('Hanshin selector', 'Tokyo selector', 'Sapporo selector', 'Kyoto selector return',
                 'F8 restores native course', 'F8 restores Kyoto', 'walker reattached after switching',
                 'rain settles', 'Finish selector faults=0'):
        require(item in select, item)
    stops = list(records(d / 'stops.csv'))
    require(len(stops) == len({x['stop'] for x in stops}) == 30, 'spot count')
    for r in stops:
        require(all(r[k] == 'True' for k in ('snap', 'head', 'body', 'view')), r)
    faces = list(records(d / 'faces.csv'))
    require(len(faces) == 16 and {(int(r['location']), int(r['weather'])) for r in faces} ==
            {(k, w) for k in (0, 6, 13, 18) for w in range(4)}, 'weather coverage')
    for r in faces:
        roof, gain, sky = r['location'] != '0', float(r['gain']), float(r['sky'])
        # Daylight checks use the actual sky attenuation and roof masks.
        previous = sky + (1-sky)*(.86 if roof else 0)
        fill = .31 if r['weather']=='3' else .25
        target = 1-(1-sky)*(1-fill)*(.11 if roof else 1)
        require(r['covered']==str(roof) and abs(gain-target)<.00015 and
                (gain==1 and int(r['slots'])==0 if r['weather']=='0' else
                 int(r['slots'])>0 and previous<gain<1 and gain<=previous*(1.02 if roof else 1.10)), r)
    photos = sorted(d.glob('*.jpg'))
    for file in photos:
        with Image.open(file) as im:
            require(im.size == (2560, 1440), file)
            im.verify()
    require(len(photos) >= 231, len(photos))
    # Probe only pixels inside the LED faces at the fixed 2K eye positions.
    for stem in ('vision-night', 'vision-aux-night'):
        with Image.open(d / (stem + '.jpg')) as im:
            values = sorted(max(im.getpixel((x, y))) for y in range(650, 775, 2) for x in range(963, 1597, 2))
        require(values[int(.99*len(values))] > 128, stem+' night display too dim')
    vaults = list(records(d / 'vaults.csv'))
    wanted = set()
    for layer in ('Hedges','Rails'):
        for obj in records(q / layer / 'jumps.csv'):
            for side in ('1','-1'):
                for rate in ('30','60','120'):
                    gaits = ['stop']
                    if obj['role']=='jump':
                        gaits.append('jog')
                        if rate=='60':
                            gaits.extend(('left','right'))
                    for gait in gaits:
                        wanted.add((obj['id'],side,rate,gait))
    actual = {(r['target'],r['side'],r['hz'],r['mode']) for r in vaults}
    require(len(vaults)==len(actual) and actual==wanted and len(actual)>=172, 'vault roster')
    for r in vaults:
        require(all(r[k]=='True' for k in ('accepted','grounded','ok')) and
                all(r[k]=='0' for k in ('body','head','view')), r)
    traces=set()
    for key, series in groupby(records(d/'vault-frames.csv'), lambda row: tuple(row[k] for k in ('target','side','hz','mode'))):
        require(key not in traces, key)
        traces.add(key)
        frames=list(series)
        check_frames(frames)
        require(len(frames)>12 and max(float(r['jump']) for r in frames)>1., key)
        require(float(frames[-1]['jump'])==0., key)
        end=float(frames[-1]['along'])
        require(end<0 if key[0] in ('EastWall','HorseWall') else end>0, key)
    require(traces==wanted, 'missing vault trace')
    panes = list(records(d / 'windows.csv'))
    require(len(panes)==16 and {(p['stand'],p['level'],p['side'],p['opening']) for p in panes} ==
            {(s,h,v,t) for s in ('Goal','Station') for h in ('2','3') for v in ('1','-1')
                       for t in ('True','False')}, 'missing pane checks')
    for p in panes:
        progress = float(p['along'])
        require(int(p['frames'])>30 and p['ok']=='True' and
                all(p[k]=='0' for k in ('body','head','camera','ground')) and
                (progress > .95 if p['opening']=='True' else -.49 < progress < -.20), p)
    lighting = {f'Light-{point}-{state}' for point in
                ('Goal','Bowl','HedgeLowMound','HedgeOuter','kyoto-dirt-macro','kyoto-turf-macro','Surface-station')
                for state in ('0-1','0-0','1-1','2-1','3-1','0-2','0-3')}
    require(lighting == {p.stem for p in photos if p.stem.startswith('Light-')}, 'lighting coverage')
    deck = json.loads((q/'deck.json').read_text(encoding='utf-8-sig'))
    require(not any(deck['interiorPairs'].values()) and deck['walk'] < .02, 'coplanar surfaces')
    grade = json.loads((d/'grade.json').read_text(encoding='utf-8-sig'))
    require(len(grade['runs']) == 8 and all(grade[key]['maxProtrusionMm']<.1 and
            grade[key]['maxJointErrorMm']<.1 for key in ('front','station')), 'apron crossings')
    motion = json.loads((d/'motion.json').read_text(encoding='utf-8-sig'))
    require(all(motion[k][v]['pairs']==13 and motion[k][v]['points']>600000
                for k in ('deck','sand') for v in ('before','after')), 'motion sequence')
    perf = performance(q, a.perf)
    routes, paths = check_routes(d, load_targets(q))
    summary = dict(run=a.base, routes=len(routes), frames=sum(int(r['steps']) for r in routes.values()),
                   legs=sum(int(r['legs']) for r in routes.values()),
                   metres=round(sum(float(r['distance']) for r in routes.values()), 3),
                   maxEndGap=max(float(r['endGap']) for r in routes.values()), stops=len(stops),
                   windowChecks=len(panes), lightingViews=len(lighting), gradeChecks=len(grade['runs']),
                   maxGradeStepMm=max(r['maxStepMm'] for r in grade['runs'].values()),
                   maxGradeSupportErrorMm=max(r['maxSupportErrorMm'] for r in grade['runs'].values()),
                   motion=motion, photos=len(photos), vaults=len(vaults), conditions=len(faces), approaches=dict(tag_angles), performance=perf)
    return summary, routes, paths, photos


ALBUMS = {
    '玻璃与铺装': 'Light-Goal-0-1=终点侧三层通廊 Light-Bowl-0-1=从座位回望 Light-Surface-station-0-1=车站侧三层 Light-Goal-2-1=雨天幕墙 Light-Goal-0-3=入夜后 glass-Goal-3-1-pane=角色贴近玻璃 glass-Station-3--1-gate=从门洞通过 Surface-move-deck-04=二层地砖 Apron-front-grade=看台前沿接坡 Apron-station-grade=车站侧接坡 walk-Apron-front-across=前沿横穿 walk-Apron-station-strip=沿缝实跑',
    '草地砂地与灌木': 'Light-kyoto-turf-macro-0-1=混播草皮 Light-kyoto-dirt-macro-0-1=砂面近景 Light-kyoto-turf-macro-2-1=雨中草叶 Light-kyoto-dirt-macro-2-1=湿砂与蹄印 Light-HedgeLowMound-0-1=低矮灌丛 Light-HedgeOuter-0-1=弯道高篱 Light-HedgeOuter-0-2=日落后的高篱 Light-HedgeLowMound-3-1=降雪中的低灌木 kyoto-turf-straight=终点直道 kyoto-dirt-third=砂地第三弯',
    '复核机位': 'RailWinnerTurn=胜马道内弯 RailWinnerYard=两侧横梁 RailLakeBracket=湖畔托臂 RailServiceGate=通行开口 HedgeGateEnd=斜收口 HedgeGateSlope=绿篱字牌 HedgeFlagpole=旗杆下 HedgeThird=三号障碍外侧 HedgeLowMound=近景灌木 HedgeOuter=外圈高篱 Station-lawn=车站侧草坪 Goal-end=终点侧看台端部 Apron-smart=看台前缘',
    '低栏与绿篱': 'side-lake=湖畔白绿栏 vault-green=草地护栏 vault-blue=内场栏杆 side-white=胜马道窄栏 vault-ThirdLow=矮篱 side-ThirdMid=宽篱 side-Mound=矮灌木 vault-EastWall=外场高篱阻挡',
    '场地': 'south=弁天池与南立面 above=场地与淀川水系 home=终点直道 goal-side=终点侧看台 station-side=车站侧看台 vision=草地大屏 vision-night=夜间大屏',
    '赛道': 'practice-inner=可开关的内圈训练线 kyoto-third-fork=第三弯分岔 kyoto-outer-rise=淀之坂上行 kyoto-outer-descent=外圈下坡 kyoto-fourth-merge=第四弯合流 kyoto-rail=内栏 kyoto-turf-macro=草皮近景 kyoto-dirt-macro=砂面近景 gate-dirt1400=砂地1400米起点',
    '看台': 'Goal-2F=终点侧二层 Goal-seats=观赛席 Goal-glass=玻璃幕墙 Public-stands=公共座席 Station-stairs=车站侧楼梯 Station-7F=七层包间 Station-crown=车站侧屋面 stop-13=电梯厅 walk-Link-3F=三层连接廊 Roof-service=屋顶设备 Paddock-open=亮相圈 Paddock-eaves=木格檐下',
    '入场': 'yodo-way=入口导向 yodo-span=淀站连廊 yodo-gate=车站门 railway=京阪线 hidamari=阳光广场 komorebi=木构平台 West-ramp=西侧坡道 walk-Garden-ramp=坡道实跑 walk-grove-rise=林带实跑',
    '内场': 'LakeGrass=池岸 BentenGate=弁天岛 EastCutApproach=东侧坡道 EastCutLining=东侧通道 LakeCutApproach=池侧坡道 LakeCutLining=池侧通道 walk-LakeCutBack=池侧回程 KyotoHurdle2=水障 flight-2-1=水障腾越 bank=土坡落脚 bank-reverse=反向上坡',
    '夜间照明': 'vision-aux-night=副屏计时 stands-night=南立面开灯 Goal-2F-night=终点侧二层照明 Station-7F-night=七层包间照明 yodo-way-night=淀站连廊照明 EastCutLining-night=东侧通道照明 LakeCutLining-night=池侧通道照明',
    '天气': 'climate-0=晴天 climate-1=阴天 climate-2=雨天 climate-3=雪天 face-0-2=雨天室外面光 face-6-2=雨天座席面光 face-13-2=雨天电梯厅 face-18-2=雨天淀站',
}


def compare(q, tag):
    views={'Surface-station':'车站侧三层玻璃','Surface-window':'二层通廊','Surface-outside':'从座席看玻璃',
           'Surface-move-deck-00':'沿着二层玻璃跑动','Surface-move-sand-00':'砂地跑动','Surface-move-grass-00':'草地跑动',
           'Apron-front-grade':'看台前沿接坡','Apron-station-grade':'车站侧接坡','kyoto-turf-macro':'混播草皮',
           'kyoto-dirt-macro':'砂地近景','kyoto-turf-straight':'终点直道','kyoto-dirt-third':'砂地第三弯',
           'RailWinnerTurn':'胜马道弯栏','RailLane':'胜马道直段','HedgeFlagpole':'旗杆旁的灌木',
           'HedgeGateEnd':'湖边绿篱的斜收口','HedgeGateSlope':'斜坡白字','HedgeLowMound':'单株灌木','HedgeThirdJoin':'三号障碍旁的绿篱',
           'HedgeOuter':'外圈高篱','LawnWest':'草坪上空','RoadWest':'草坪地面','Goal-end':'看台端部',
           'Apron-smart':'看台前沿','RailLakeBracket':'栏杆托臂','EastFence':'地下通道旁'}
    pairs=[(code,desc) for code,desc in views.items() if
           all((q/folder/(code+'.jpg')).is_file() for folder in ['Baseline/Original',tag])]
    if not pairs:
        return ''
    menu=''.join(f'<option value="{k}">{v}</option>' for k,v in pairs)
    return f"""<h2>同机位对照</h2><div class="map" id="compare">
    <div class="tools"><select id="paired" aria-label="机位">{menu}</select>
    <a id="old-file" target="_blank" rel="noopener">左侧 · 原版</a>
    <a id="new-file" target="_blank" rel="noopener">右侧 · 修订版</a></div>
    <div class="slit"><img id="fresh" alt="修订版"><img id="prior" alt="原版"><span></span></div>
    <input type="range" min="0" max="100" value="42" id="divider" aria-label="移动分界线">
    <div id="sequence" hidden><label for="motion">移动镜头</label>
    <input type="range" min="0" max="13" value="0" id="motion"><output id="counter"></output></div>
    <script>
    (()=>{{
      const el=id=>document.getElementById(id), selector=el('paired'), divider=el('divider');
      const frame=el('motion');
      const selectView=()=>{{
        const sweep=selector.value.startsWith('Surface-move-');
        el('sequence').hidden=!sweep;
        el('counter').textContent=(Number(frame.value)+1)+' / 14';
        const path=(sweep?selector.value.slice(0,-2)+frame.value.padStart(2,'0'):selector.value)+'.jpg';
        el('fresh').src=el('new-file').href='{tag}/'+path;
        el('prior').src=el('old-file').href='Baseline/Original/'+path;
      }};
      const split=()=>el('compare').style.setProperty('--split',divider.value+'%');
      selector.onchange=()=>{{frame.value='0';selectView()}};
      frame.oninput=selectView;divider.oninput=split;selectView();split();
    }})();
    </script></div>"""


def build_page(q, a, result, routes, paths, photos):
    def group(k):
        if k.startswith(('lap-', 'pace-', 'measure-')):
            return '整圈'
        if k.startswith(('turf', 'dirt')):
            return '起跑'
        if k.removeprefix('back-').startswith(('EastCut', 'LakeCut', 'Bank', 'Benten', 'Infield', 'RailService')):
            return '内场'
        if k.removeprefix('back-').startswith(('grove', 'Yodo', 'Hidamari', 'Garden', 'South')):
            return '入场与林带'
        return '看台与亮相圈'

    colors = {'整圈': '#f6c174', '起跑': '#ff9273', '内场': '#97d7ff',
              '入场与林带': '#bde979', '看台与亮相圈': '#f3aecd'}
    strokes, options, legend = [], [], []
    for g, color in colors.items():
        legend.append(f'<span style="color:{color}">● {g}</span>')
        options.append(f'<optgroup label="{g}">')
        for name, pts in paths.items():
            if group(name) != g:
                continue
            code = escape(name)
            options.append(f'<option value="{code}">{code}</option>')
            xy = ' '.join(f'{x:g},{z:g}' for x, z in pts)
            strokes.append(f'<polyline id="p-{code}" stroke="{color}" points="{xy}"/>')
        options.append('</optgroup>')
    all_xy = [p for pts in paths.values() for p in pts]
    low = [math.floor(min(p[i] for p in all_xy) - 38) for i in (0, 1)]
    edge = [math.ceil(max(p[i] for p in all_xy) + 38 - low[i]) for i in (0, 1)]
    view = ' '.join(map(str, [*low, *edge]))
    cards, controls, seen = [], [], set()
    for i, (genre, line) in enumerate(ALBUMS.items()):
        controls.append(f'<button aria-pressed="{str(i==0).lower()}" data-cat="{i}">{genre}</button>')
        for item in line.split():
            code, desc = item.split('=')
            photo = q / a.base / (code + '.jpg')
            require(photo in photos and code not in seen, photo)
            seen.add(code)
            file = photo.relative_to(q).as_posix()
            hidden = ' hidden' if i else ''
            cards.append(f'<a data-group="{i}"{hidden} href="{file}" target="_blank" rel="noopener">'
                         f'<img alt="{desc}" loading="lazy" width="2560" height="1440" src="{file}">'
                         f'<span>{desc}<small>2560 × 1440　↗</small></span></a>')
    laps = []
    for slug, title, jra, rail in [('turf-inner', '草地内圈', 1782.8, 1783.180),
                                    ('turf-outer', '草地外圈', 1894.3, 1891.643),
                                    ('dirt', '砂地', 1607.6, 1599.174)]:
        vals = [rail]+[float(routes[k+'-'+slug]['distance']) for k in ('lap', 'pace', 'measure')]
        laps.append(f'<tr><th>{title}</th><td>{jra:.1f}</td>' +
                    ''.join(f'<td>{v:.3f}</td>' for v in vals) + '</tr>')
    total = f"{result['metres']/1000:.2f}"
    fps = result['performance']
    count = result['photos']
    focus = json.dumps({k: [float(r['distance']), int(r['steps']), float(r['endGap'])] for k, r in routes.items()})
    return f"""<!doctype html>
<html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>京都竞马场 · 淀　/　2K 实跑记录</title>
<style>
:root{{--ink:#123830;--paper:#f5f3eb;--sea:#0e3e37;--gold:#ffcd80}}*{{box-sizing:border-box}}
body{{margin:0;background:var(--paper);color:var(--ink);font:16px/1.72 'Segoe UI','Microsoft YaHei',sans-serif}}
main,header>div,footer{{width:min(92%,1190px);margin:auto}}a{{color:inherit;text-underline-offset:4px}}header{{color:white;background:#0b362e}}
header>div{{display:flex;justify-content:space-between;padding:20px 0;letter-spacing:.1em;align-items:center}}
b,small,code,td{{font-variant-numeric:tabular-nums}}small{{font-size:12px;letter-spacing:.06em}}
.hero{{position:relative;color:white;background:#123831;isolation:isolate;border-radius:4px;overflow:hidden;margin:28px auto 0}}
.hero img{{width:100%;height:clamp(325px,42vw,530px);object-fit:cover;object-position:50% 46%;display:block}}
.caption{{position:absolute;inset:0;padding:clamp(20px,4vw,56px);display:flex;flex-direction:column;justify-content:end;background:linear-gradient(transparent 42%,#051f1ce6)}}
h1,h2,h3,p{{margin:0}}h1,h2{{font-family:'Yu Mincho','Songti SC',SimSun,serif;line-height:1.3}}
h1{{font-size:clamp(42px,5vw,70px);margin:7px 0 10px;letter-spacing:.07em}}h2{{font-size:clamp(27px,3vw,38px);margin:45px 0 18px}}
em{{font:600 12px/1.6 'Segoe UI';color:var(--gold);letter-spacing:.23em;font-style:normal}}
.metrics{{display:grid;grid-template-columns:repeat(4,1fr);margin:0 0 34px;border-bottom:1px solid #c1c8bc;gap:16px;padding:24px 0}}
.metrics b{{display:block;font:500 clamp(25px,3.5vw,40px)/1.25 'Georgia',serif}}.metrics div{{color:#235e50}}
.map{{border-radius:5px;background:var(--sea);color:white;padding:24px}}
.tools,nav,.legend,footer{{display:flex;align-items:center;flex-wrap:wrap;gap:10px 22px}}.tools{{justify-content:space-between}}
select,button{{font:inherit;cursor:pointer;border:1px solid #9bafa5;background:transparent;color:inherit;padding:7px 15px;border-radius:4px;max-width:100%}}
select{{background:#0e3e37;color:white}}.legend{{font-size:14px}}#stats{{font-size:15px;color:#fcf3cc}}
svg{{width:100%;max-height:585px;display:block}}polyline{{vector-effect:non-scaling-stroke;stroke-width:2.2;stroke-linejoin:round;stroke-linecap:round}}
#layout.mark polyline{{opacity:.15}}#layout.mark polyline.on{{stroke-width:4;opacity:1;stroke:#fbd078}}
.table{{overflow:auto;margin:18px 0}}table{{border-collapse:collapse;width:100%;white-space:nowrap}}td,th{{text-align:right;padding:12px;border-bottom:1px solid #bdcabd}}th:first-child{{text-align:left}}thead{{background:#dce7db}}
.note,footer{{font-size:14px;color:#41675e}}.checks{{display:grid;grid-template-columns:repeat(2,1fr);gap:25px;margin:32px auto}}.checks div{{padding-top:16px;border-top:2px solid #48806d}}h3{{font-size:18px;margin-bottom:7px}}
nav{{margin:14px 0 22px;gap:9px}}button[aria-pressed=true]{{background:var(--sea);color:white}}button:hover{{border-color:#173b31}}
.album{{display:grid;grid-template-columns:1fr 1fr;gap:18px}}.album a{{text-decoration:none;background:#fffcf6;border-radius:4px;overflow:hidden}}.album a:hover{{box-shadow:0 2px 12px #173b3129}}
.album img{{display:block;width:100%;height:auto}}.album span{{padding:10px 16px;display:flex;justify-content:space-between;align-items:center}}.album small{{color:#4b6a5a}}
details{{margin:24px 0}}summary{{cursor:pointer;font-weight:600}}details a{{display:inline-block;margin-right:18px;font-size:14px}}footer{{padding:30px 0;border-top:1px solid #c1c8bc}}
@media(max-width:700px){{.album,.checks{{grid-template-columns:1fr}}.metrics{{grid-template-columns:1fr 1fr}}.map{{padding:13px}}header>div{{font-size:14px}}header small{{display:none}}}}
#compare .slit{{position:relative;aspect-ratio:16/9;overflow:hidden}}
#compare .slit img{{position:absolute;inset:0;width:100%;height:100%}}
#prior{{clip-path:inset(0 calc(100% - var(--split)) 0 0)}}
#compare .slit span{{position:absolute;left:var(--split);height:100%;border-left:2px solid white;box-shadow:0 0 5px #0007}}
#motion{{width:60%;vertical-align:middle;accent-color:var(--gold)}}
#divider{{width:100%;accent-color:var(--gold);cursor:ew-resize;margin:14px 0 0}}
</style>
<header><div><b>淀　/　KYOTO RACECOURSE</b><small>10008　 ·　 2025 AUTUMN　 /　 A COURSE</small></div></header>
<main><div class="hero"><img src="{a.base}/south.jpg" alt="从南面看弁天池与两座看台"><div class="caption">
<em>UNITY PLAYER　 /　 2560 × 1440</em><h1>京都竞马场</h1><p>从京阪淀站到终点直道　·　改建后秋季场景</p></div></div>
<div class="metrics"><div><b>{result['routes']}</b>条路线记录</div><div><b>{total} km</b>角色累计水平里程</div>
<div><b>{result['frames']:,}</b>个移动与落脚样本</div><div><b>{count}</b>张 2K 实机原图</div></div>
{compare(q,a.base)}
<p class="note">左右拖动分界线查看同机位的两版原图。选择跑动机位后可逐帧移动镜头，每帧前移 13.7 厘米。下方的角色路线由游戏控制器独立实跑。</p>
<div class="checks">
<div><h3>幕墙与出入口</h3>两座看台的二层和三层，从内外两侧各做一次贴靠和通行测试，合计 {result['windowChecks']} 组。玻璃根据视角反射天空与灯带，加入防撞圆点。<a href="{a.base}/windows.csv">双向检查</a></div>
<div><h3>两处铺装接坡</h3>在两处接缝沿线和横向往返，实测相邻脚点最大高差 {result['maxGradeStepMm']:.2f} 毫米。<a href="{a.base}/grade.json">坡面数据</a>　<a href="deck.json">楼板叠面检查</a></div>
<div><h3>同一地面点的亮度变化</h3>按运动方向将上一帧投回地面。通廊平均绝对差从 {result['motion']['deck']['before']['mean']:.2f} 到 {result['motion']['deck']['after']['mean']:.2f}，砂地从 {result['motion']['sand']['before']['mean']:.2f} 到 {result['motion']['sand']['after']['mean']:.2f}。每处 13 对画面，亮度范围 0 至 255。纹理对比、压缩、细小石粒和视角都会影响结果。<a href="{a.base}/motion.json">原始统计</a></div>
<div><h3>天空光与反射</h3>用赛场几何估算地面与灌木之间的一次漫反射，按时段和天气调整。7 处机位共 {result['lightingViews']} 张原图，以 Light 开头。受风摆动的草叶仅做目视对照。</div>
</div>
<h2>角色走过的路线</h2><div class="map">
<div class="tools"><select aria-label="实跑路线" id="route"><option value="">全部路线</option>{''.join(options)}</select>
<span id="stats" aria-live="polite"></span></div>
<svg id="layout" viewBox="{view}" role="img" aria-label="角色水平投影"><defs><pattern id="grid" width="100" height="100" patternUnits="userSpaceOnUse"><path d="M100 0H0V100" fill="none" stroke="#305a4f"/></pattern></defs>
<rect x="{low[0]}" y="{low[1]}" width="{edge[0]}" height="{edge[1]}" fill="url(#grid)"/>
<g fill="none">{''.join(strokes)}</g></svg>
<div class="legend">{''.join(legend)}<small>每格 100 米</small></div></div>
<p class="note">图中每 35 个样本取一个点，使用本地坐标，重叠路径可用上方菜单分开查看。每段路线在起点放置一次角色，随后模拟输入驱动原控制器，按 60 Hz 记录。检测结果仅覆盖所测路线、角色及相机距离。</p>
<div class="table"><table><thead><tr><th>单位　米</th><th>JRA 标称</th><th>模型一米线</th><th>近栏慢跑</th><th>近栏快跑</th><th>训练线实跑</th></tr></thead><tbody>{''.join(laps)}</tbody></table></div>
<p class="note">模型一米线从内栏顶梁中轴向外偏移 1 米，缺口处插值。近栏实跑目标离栏约 1.10 米。训练线独立调节偏移以接近标准里程，无法据此推断真场测绘精度。按 V 进入探索，B 切换位置，F9 轮换训练线，Y 切换天气。</p>
<div class="checks">
<div><h3>碰撞与通行</h3>逐一检查 {result['legs']:,} 段路径的地面、身体、头部与相机。最大终点偏差 {result['maxEndGap']*100:.2f} 厘米。完成两座看台楼梯、连廊、亮相圈、两条地下通道及站前桥的实跑。电梯厅为静态场景，地道走向为推定。</div>
<div><h3>低栏与绿篱</h3>在 30、60、120 Hz 下检查两个方向的起跳和落地，60 Hz 加测左右 12° 斜向助跑，高篱检查阻挡。共 {result['vaults']} 组。<a href="{a.base}/vaults.csv">逐项结果</a>　<a href="{a.base}/vault-frames.csv">逐帧数据</a></div>
<div><h3>八处障碍与一处土坡</h3>沿正向、反向和左右各 9° 进行贴靠与腾越。第九处另行双向测试起跳、坡顶着地和从高处回到地面。<a href="{a.base}/flight.csv">腾越记录</a>　<a href="{a.base}/bank.csv">坡顶记录</a></div>
<div><h3>赛场与天气</h3>验证京都、阪神、东京、札幌及原景切换。对照四种天气下的赛道、室内座席、电梯厅和淀站面光，检查 30 个定位点。<a href="{a.base}/faces.csv">采样表</a>　<a href="{a.selector}-12.log">切换日志</a></div>
<div><h3>窗口帧时间</h3>本机 DX12 隐藏窗口，限制 60 帧，5 处各取 480 帧。中位 {fps['medianMs']:.2f} ms，P95 为 {fps['p95Ms']:.2f} ms。场景为一段跑动与四处原地环视。<a href="{a.perf}/milliseconds.csv">查看数据</a></div>
</div>
<h2>沿途实景</h2><nav>{''.join(controls)}</nav>
<div class="album">{''.join(cards)}</div>
<details><summary>全部 {count} 张原图</summary>{' '.join(f'<a href="{a.base}/{escape(f.name)}" target="_blank" rel="noopener">{escape(f.stem)}</a>' for f in photos)}</details>
</main><footer><a href="{a.base}/routes.csv">路线清单</a><a href="{a.base}/laps.json">整圈复算</a>
<a href="{a.base}/acceptance.json">验收摘要</a><a href="{a.base}/avatar.csv">完整脚点 CSV</a><a href="https://www.jra.go.jp/facilities/race/kyoto/course/">JRA 赛道资料</a>
<a href="https://www.openstreetmap.org/copyright">© OpenStreetMap contributors · ODbL</a>
<a href="https://maps.gsi.go.jp/development/demtile.html">国土地理院 · 加工标高</a></footer>
<script>
const data={focus},menu=document.querySelector('#route'),map=document.querySelector('#layout');
function update(){{
 const k=menu.value, item=data[k];
 map.classList.toggle('mark',!!k);
 map.querySelectorAll('polyline').forEach(e=>e.classList.toggle('on',e.id==='p-'+k));
 if(k){{const path=document.getElementById('p-'+k);path.parentNode.appendChild(path)}}
 document.querySelector('#stats').textContent=item?item[0].toFixed(2)+' 米　'+item[1].toLocaleString()+' 个采样点　终点偏差 '+(item[2]*100).toFixed(2)+' 厘米':'总计 {total} 公里　·　含重复及回程';
}}
menu.onchange=update;update();
document.querySelectorAll('[data-cat]').forEach(b=>b.onclick=()=>{{
 document.querySelectorAll('[data-cat]').forEach(t=>t.setAttribute('aria-pressed',String(t===b)));
 document.querySelectorAll('[data-group]').forEach(c=>c.hidden=c.dataset.group!==b.dataset.cat)
}});
</script></html>"""


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('root', type=Path)
    for name, tag in [('base', 'Final2K'), ('reverse', 'BackJump'), ('left', 'SkewPlus'),
                      ('right', 'SkewMinus'), ('selector', 'SelectorDX12'), ('perf', 'PerfDX12')]:
        p.add_argument('--'+name, default=tag)
    args = p.parse_args()
    require(all(re.fullmatch('[a-zA-Z0-9_-]+', v) for v in vars(args).values() if isinstance(v, str)), 'tag')
    result, routes, paths, photos = inspect(args.root, args)
    html = build_page(args.root, args, result, routes, paths, photos)
    for href in re.findall(r'(?:href|src)="([^"]+)"', html):
        require(href.startswith('https://') or href == args.base+'/acceptance.json'
                or (args.root/href).is_file(), href)
    meta = json.dumps(result, indent=2)
    (args.root / args.base / 'acceptance.json').write_text(meta+'\n', encoding='utf-8')
    (args.root / 'Review.html').write_text(html, encoding='utf-8')
    print(meta)


if __name__ == '__main__':
    main()
