"""Generate an offline inspection page. Only measured trajectories and original PNGs."""
from pathlib import Path
from itertools import groupby
import json, csv, struct, math
from ChukyoVerify import root, version, folder, tag, read
audit=json.loads((root/f'audit-{version}.json').read_text(encoding='utf8'))
def pack(k):
    dest=folder(k,12)
    runs={r['run']:r for r in read(dest/'routes.csv')}
    closed=k=='Tracks'
    fields=('u','n','height') if closed else ('x','z','y')
    with (dest/('avatar.csv' if closed else 'travel.csv')).open(encoding='utf-8-sig') as fh:
        for run,rows in groupby(csv.DictReader(fh),key=lambda r:r['run']):
            meta=runs[run]
            stride=math.ceil(int(meta['steps'])/550)
            path=[]
            for i,row in enumerate(rows):
                if i%stride==0 or i+1==int(meta['steps']):
                    path.append([round(float(row[f]),3) for f in fields]+[int(row['frame'])])
            assert i+1==int(meta['steps']) and meta['ok']=='True'
            yield run,dict(points=path,meters=round(float(meta['distance']),2),
                          gap=round(100*float(meta['endGap']),2),frames=i+1,tag=k)
data={}
near='Near' in audit['counts']
for category in (['Near'] if near else [])+['Tracks','Through','Park','Stands']:
    data.update(pack(category))
images={
'Stands':[
 ('view-chukyo-stand','主看台全貌'),('view-pegasus-wing','飞马馆 · 赛道侧'),('view-twin-hat','双帽馆 · 玻璃外廊'),
 ('view-pegasus-seats','飞马馆看台'),('view-pegasus-box','五层观赛区'),('view-glass-hall','玻璃席走廊'),
 ('view-paddock-high','亮相圈与弧形看台'),('view-paddock-fan','弧形观景廊'),('view-horse-ramp','马道与回廊'),
 ('view-ticket-hall','一层大厅'),('view-media-screen','映像厅'),('view-food-hall','餐饮区'),
 ('view-panorama-station','名铁展车 · 原址站棚'),('view-panorama-platform','站台与栏杆'),('view-panorama-cabin','车厢内部'),
 ('stop-13','展车站台落点'),('twin-seat-5-out-end','双帽馆五层复测'),('pegasus-seat-3-out-mid-1','飞马馆三层实跑')],
'Tracks':[
 ('lap-turf-start','草地起步'),('pace-turf-mid-4','草地快跑'),('lap-dirt-mid-2','砂地小跑'),
 ('gate-turf1600','草地 1600 米闸位'),('dirt1400-mid-1','砂地 1400 米 · 草上发走'),('view-track-climb','终点前的上坡'),
 ('view-track-bank','弯道外缘'),('view-track-rail','护栏连接处'),('view-track-home','直道'),
 ('view-track-grass','近景草叶'),('view-track-dirt-near','砂道纹理'),('view-track-dirt-curve','砂道弯心')],
'Park':[
 ('view-board','计时屏与赛道图'),('view-town','丰明市与名古屋市绿区'),('view-stage','内场活动舞台'),
 ('view-park-mouth','展车旁的公园入口'),('public-park-out-mid-1','去程 · 公园地下道'),('public-park-back-mid-2','返程 · 弯道'),
 ('view-under-turf','跑道下方'),('winner-parade-out-mid-2','通往亮相圈'),('view-horse-cross','马道交叉口'),
 ('view-pony','小马围场'),('pony-pens-out-start','修正围栏后的入口'),('view-park-curve','内场侧坡口')],
'Through':[('panorama-to-twin-out-mid-2','展车至双帽馆'),('paddock-to-pegasus-back-mid-1','飞马馆至亮相圈'),('apron-to-roof-hall-out-end','从前场抵达六层')],
'Jumps':[('press-hurdle1','一号 · 助跑'),('air-hurdle1','一号 · 飞越'),('air-hurdle6','六号 · 飞越'),('exit-hurdle6','六号 · 落地后跑出')]
}
captions={'Stands':'看台与展车','Tracks':'赛道与闸位','Park':'地下通道与内场','Through':'连续通行','Jumps':'临时置障'}
if near:
    captions['Near']='近景实跑'
    images['Near']=[('near-service-out-mid-1','砂道旁服务路'),('near-hedge-out-mid-1','绿篱外草地'),
        ('near-hedge-back-mid-2','雨天返程'),('near-lodge-out-mid-1','长屋与绿篱之间'),
        ('near-yard-out-mid-1','围场洗马垫'),('west-depot-out-mid-2','西侧库房')]
def url(k,name):
    p=folder(k,12)/(name+'.png')
    with p.open('rb') as f:
        assert struct.unpack('>II',f.read(24)[16:24])==(2560,1440),p.name
    return p.relative_to(root).as_posix()
def photo(k,name,label):
    path=url(k,name)
    return f'<a class="tile" href="{path}" target="_blank"><img loading="lazy" alt="{label}" src="{path}"><span>{label}　↗</span></a>'
gallery=''.join('<details '+('open' if k=='Stands' else '')+'><summary>'+captions[k]+' <small> / '+str(len(rows))+'</small></summary><div class="tiles">'+''.join(photo(k,*r) for r in rows)+'</div></details>' for k,rows in images.items())
weathers=[(url('Tracks','finish-weather-'+str(i)),t) for i,t in enumerate(['晴天','阴天','雨天','降雪'])]
weathers.append((url('Tracks','finish-rain-night'),'雨夜'))
weathers.append((url('Tracks','overview'),'场区俯瞰'))
weathers.extend([('Survey/stock-overview.png','原场俯瞰'),('Survey/stock-finish.png','原场直道')])
weatherButtons=''.join(f'<button data-src="{src}">{label}</button>' for src,label in weathers)
records=''
for k,name in [('Tracks','赛道'),('Through','连续通行'),('Stands','看台'),('Park','通道与围场'),('Jumps','置障'),('Select','切场'),('Perf','窗口帧时间')]+([('Near','近景实跑')] if near else []):
    links=[]
    for api in [12,11]:
        ff=folder(k,api)
        fn={'Select':None,'Perf':'milliseconds.csv','Jumps':'jumps.csv'}.get(k,'routes.csv')
        s=f'<a href="{ff.name}-{api}.log">DX{api} 日志</a>'
        if fn: s+=f'　<a href="{ff.name}/{fn}">CSV</a>'
        links.append(s)
    records+='<tr><td>'+name+'</td><td>'+'</td><td>'.join(links)+'</td></tr>'
perf=''
sites=[('终点行进','0'),('飞马馆转动镜头','5'),('围场转动镜头','22')]
if '23' in audit['DX12']['sites']:
    sites.extend([('长屋绿篱转动镜头','23'),('马圈前庭转动镜头','24')])
for name,spot in sites:
    line=[name]
    for api in [12,11]:
        m=audit[f'DX{api}']['sites'][spot]
        line.append(f"{m['fps']:.1f}　/　{m['p99_ms']:.1f}　/　{m['slow_fps']:.1f}")
    perf+='<tr><td>'+'</td><td>'.join(line)+'</td></tr>'
total=sum(x['meters'] for x in audit['counts'].values())
html="""<!doctype html><html lang="zh-CN"><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>中京竞马场　|　2K 角色实跑</title>
<style>
:root{--dark:#083c36;--ink:#162e2c;--gold:#dbad58;--line:#cddcd6;--muted:#526963}
*{box-sizing:border-box}body{margin:0;background:#f4f5f1;color:var(--ink);font:16px/1.7 "Microsoft YaHei UI","Noto Sans CJK SC",sans-serif}
main,header>div{max-width:1200px;margin:auto;padding:0 5%}
header{background:var(--dark);color:white;padding:34px 0 115px;border-top:5px solid var(--gold)}
header>div{display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap}
h1,h2,p{margin:0}h1{font-size:clamp(27px,4vw,45px);letter-spacing:.09em}
h2{font-size:25px;letter-spacing:.035em;margin:0 0 12px}h2 small,header small{color:#ae752b;letter-spacing:.14em;font:bold 12px 'Segoe UI';display:block;margin-bottom:3px}
header small{color:#e9c888}header span{color:#d4e3da;font-size:14px}
main{margin-top:-86px;padding-bottom:55px}main>section{margin-top:38px}p{font-size:14px;color:var(--muted);margin:10px 0}
a{color:#11655a;text-underline-offset:4px}#hero img,.tile img{width:100%;height:100%;object-fit:cover;display:block}
#hero img{border-radius:7px;aspect-ratio:16/9;height:auto}nav{display:flex;flex-wrap:wrap;gap:7px;padding:13px 0 0}
button,select{font:inherit;font-size:14px;cursor:pointer;background:#fff;border:1px solid #becfc7;padding:7px 14px;border-radius:5px;color:var(--ink)}
button.on,button:hover{background:var(--dark);color:white;border-color:var(--dark)}
.metrics{margin-top:20px;display:grid;grid-template-columns:repeat(4,1fr);gap:15px}
.metrics div{border-left:2px solid var(--gold);padding-left:17px;font-size:14px;color:var(--muted)}
strong{font:bold 29px Georgia,serif;color:var(--dark);display:block}
.box{border:1px solid var(--line);padding:23px;background:white;border-radius:7px}.inset{display:flex;align-items:center;gap:10px;justify-content:space-between;flex-wrap:wrap}
#plan{background-color:#0d443e;background-image:radial-gradient(#326159 .8px, transparent 1px);background-size:19px 19px;margin-top:16px}
svg{width:100%;height:auto;display:block;border-radius:5px}#grade{background:#f1f4f0;margin-top:8px}
input{accent-color:var(--dark);width:100%;cursor:pointer}#now,#stats{font-size:14px;font-variant-numeric:tabular-nums}
summary{padding:14px 0;font-size:18px;font-weight:bold;cursor:pointer;color:var(--dark);border-top:1px solid var(--line)}
summary small{color:#687e76}.tiles{display:grid;grid-template-columns:repeat(3,1fr);gap:16px;margin:0 0 17px}
.tile{text-decoration:none;background:white;border-radius:5px;overflow:hidden;font-size:14px}
.tile span{display:block;padding:8px 12px}.tile img{height:auto;aspect-ratio:16/9}.tile:hover{outline:2px solid var(--gold)}
table{border-collapse:collapse;width:100%;font-size:14px;text-align:left;font-variant-numeric:tabular-nums}
td,th{border-bottom:1px solid var(--line);padding:10px 6px}th{background:#e3ebe5}
@media(max-width:750px){.tiles,.metrics{grid-template-columns:repeat(2,1fr)}.box{padding:12px}td,th{font-size:12px}select{max-width:100%}strong{font-size:25px}}
</style>
<header><div><div><small>CHUKYO　 /　 10007　　　　A COURSE</small><h1>中京竞马场</h1></div><span>实跑记录　·　2560 × 1440　·　DX12 / DX11</span></div></header>
<main>
<a id="hero" target="_blank" href="@FRONT@"><img id="large" src="@FRONT@" alt="主看台全貌"></a>
<nav><button class="on" data-src="@FRONT@">主看台</button>@WEATHER@</nav>@NEAR@
<div class="metrics"><div><strong>@LENGTH@ km</strong>每套图形接口的路线合计</div><div><strong>4 + 7</strong>闭合圈与起跑合流段</div><div><strong>@WALKS@ × 2</strong>步行路线与往返方向</div><div><strong>@CLOSE@ cm</strong>最大整圈闭合差</div></div>
<section><h2><small>01　 /　 RUN LOG</small>角色走过的路线</h2>
<div class="box"><div class="inset"><select aria-label="选择路线" id="runs"></select><span id="stats"></span></div>
<svg viewBox="0 0 960 312" id="plan" role="img" aria-label="水平足迹，右侧为正 X，上方为正 Z">
<g id="background"></g><polyline id="line" stroke="#edd192" stroke-width="3" fill="none" stroke-linejoin="round"/>
<circle id="origin" r="7" stroke="#b1ece3" stroke-width="2" fill="none"/><circle id="dot" r="6" fill="white" stroke="#e56c4a" stroke-width="3"/>
</svg>
<svg viewBox="0 0 960 104" id="grade" role="img" aria-label="脚下地面高程"><polyline id="alt" stroke="#136658" fill="none" stroke-width="2"/><line y1="4" y2="100" id="cursor" stroke="#c7743c" stroke-width="2"/></svg>
<input aria-label="沿实跑轨迹定位" id="progress" type="range" min="0" value="0">
<div class="inset"><span id="now"></span><a id="raw" href="#">逐步记录 ↗</a></div>
</div>
<p>选择任一路线并拖动滑块。上图以相同比例绘制世界坐标 X、Z，浅蓝圈为首条记录，金线为实跑足迹。下图是同一时刻的地面高度，纵向按该路线单独缩放。显示取样后的足迹，指标使用完整记录。每条路线分别起步，路程包含往返和重叠段，未计入障碍试跳。</p>
<p>按 2012 年改建后的左回赛道和 2025 年第二回前四天的 A 栏重建。为对齐现有闸位和支线，保留原生网格。草地、砂地内栏外移 1 米的测线分别长 1759.422、1581.616 米，比 JRA 标称多 53.522、51.616 米。起跑段只验证从闸位至合流附近。地下走向、部分室内和置障位置采用推定。</p></section>
<section><h2><small>02　 /　 FIELD NOTES</small>现场机位与角色视角</h2><p>展开分区，点击任一图片查看 2K 原图。置障逐台独立测试，检查挡停、正向和斜向飞越以及落地后的继续前进。</p>@GALLERY@</section>
<section><h2><small>03　 /　 FRAME TIME</small>窗口帧时间</h2>
<p>RTX 5070 Laptop GPU。2560 × 1440 窗口，原生渲染比例 1.0，URP 4× MSAA，目标 60 FPS。每处预热 120 帧，连续记录 480 帧。各列依次为平均 FPS、P99 帧耗时（毫秒）、最慢 1% 的等效 FPS。</p>
<table><thead><tr><th>位置</th><th>DX12</th><th>DX11</th></tr></thead><tbody>@PERF@</tbody></table>
<p>使用独立 Player 的相邻渲染帧间隔。最慢 1% 取耗时最高的 5 帧，1000 除以其平均毫秒数。结果受其他进程和帧率上限影响。固定 60 Hz 的运动模拟单独计量。</p></section>
<section><h2><small>04　 /　 EVIDENCE</small>原始记录</h2>
<table><thead><tr><th>分组</th><th>Direct3D 12</th><th>Direct3D 11</th></tr></thead><tbody>@LOGS@</tbody></table>
<p><a href="audit-@VERSION@.json">双接口复核结果</a>　·　<a href="Track/recorded-@TRACK@.json">按原网格复算高程与护栏距离</a>　·　<a href="https://www.jra.go.jp/facilities/race/chukyo/course/">JRA 赛道资料</a>　·　<a href="https://www.jra.go.jp/facilities/race/chukyo/rcmap/">场内地图</a></p>
<p>周边数据 © OpenStreetMap contributors（ODbL 1.0），地形取自日本国土地理院。保留本页与同级子目录以便离线查看。</p></section>
</main>
<script>
const data=@PATHS@,el=x=>document.getElementById(x),slider=el('progress'),runs=el('runs');
const keys={'lap-turf':'草地 · 小跑整圈','pace-turf':'草地 · 快跑整圈','lap-dirt':'砂地 · 小跑整圈','pace-dirt':'砂地 · 快跑整圈',
'panorama-to-twin':'车厢至双帽馆三层','paddock-to-pegasus':'亮相圈至飞马馆五层','apron-to-roof-hall':'前场至六层大厅',
'winner-parade':'归途马道至亮相圈','west-screen':'西坡道至大屏','inner-home':'内场与前场','public-park':'公园地下道','pony-pens':'小马围场',
'media-hall':'映像厅','paddock-gallery':'环形回廊','paddock-view':'亮相圈看台','panorama-express':'展车车厢','panorama-platform':'展车站台',
'pegasus-30-stairs':'飞马馆东楼梯','pegasus-92-stairs':'飞马馆西楼梯','pegasus-front':'飞马馆前区','pegasus-street':'飞马馆入口',
'near-service':'砂道服务路','near-hedge':'绿篱外草地','near-lodge':'长屋墙边','near-yard':'马圈前庭','west-depot':'西侧库房',
'twin-64-stairs':'双帽馆楼梯','winners-view':'获胜马匹通道'};
const groups={Near:'近景复测',Tracks:'跑道与合流',Through:'连续通行',Park:'内场与地下道',Stands:'看台与展车'};
for(const k in groups){
  if(!Object.values(data).some(r=>r.tag===k))continue;
  const g=document.createElement('optgroup'); g.label=groups[k]; runs.append(g);
  for(const [name,r] of Object.entries(data)){
    if(r.tag!==k)continue;
    const back=name.endsWith('-back'),base=back?name.slice(0,-5):name.endsWith('-out')?name.slice(0,-4):name;
    const title=keys[base]||base.replace('pegasus-seat-','飞马馆座席 · F').replace('twin-seat-','双帽馆座席 · F').replace('stand-spine-','主通廊 · F').replace('turf','草地起跑 · ').replace('dirt','砂地起跑 · ');
    g.append(new Option(title+(k==='Tracks'? '':back?'　返程':'　去程'),name));
  }
}
let pos=[];
function slide(){
  const i=Number(slider.value),r=data[runs.value],p=r.points[i],a=pos[i];
  el('dot').setAttribute('cx',a[0]);el('dot').setAttribute('cy',a[1]);
  const x=20+920*i/(pos.length-1);
  el('cursor').setAttribute('x1',x);el('cursor').setAttribute('x2',x);
  el('now').textContent='记录帧 '+p[3]+'　·　脚底标高 '+p[2].toFixed(2)+' m　·　X '+p[0].toFixed(2)+'　Z '+p[1].toFixed(2);
}
function render(){
  const r=data[runs.value],pts=r.points,range=n=>{const a=pts.map(p=>p[n]);return [Math.min(...a),Math.max(...a)]};
  const [x0,x1]=range(0),[z0,z1]=range(1),[lo,hi]=range(2),s=Math.min(900/Math.max(.1,x1-x0),260/Math.max(.1,z1-z0));
  pos=pts.map(p=>[480+(p[0]-(x0+x1)/2)*s,156-(p[1]-(z0+z1)/2)*s]);
  el('line').setAttribute('points',pos.join(' '));
  el('origin').setAttribute('cx',pos[0][0]);el('origin').setAttribute('cy',pos[0][1]);
  el('alt').setAttribute('points',pts.map((p,i)=>[20+920*i/(pts.length-1),52-80*(p[2]-(lo+hi)/2)/Math.max(.2,hi-lo)]).join(' '));
  el('stats').textContent=r.meters.toFixed(2)+' m　·　'+r.frames.toLocaleString()+' 条　·　终点差 '+r.gap.toFixed(2)+' cm';
  el('raw').href=r.tag+'@VERSION@d12/'+(r.tag==='Tracks'?'avatar':'travel')+'.csv';
  slider.max=pts.length-1;slider.value=Math.round(.28*slider.max);slide();
}
runs.onchange=render;slider.oninput=slide;render();
document.querySelectorAll('nav button').forEach(b=>b.onclick=()=>{
  document.querySelector('nav .on').classList.remove('on');b.classList.add('on');
  el('hero').href=el('large').src=b.dataset.src;el('large').alt=b.textContent;
});
</script></html>"""
summary=''
if near:
    check=audit['Near']
    summary=(f"<p>近景复测含 {check['run_count']} 个方向，总计 {check['horizontal_m']:.2f} 米，"
             f"长屋和绿篱的双侧接触最大偏差 {1000*check['contacts']['max_abs_gap_m']:.2f} 毫米。"
             "在下方选择器切换到近景路线查看足迹。</p>")
for key,value in {'NEAR':summary,'FRONT':url('Stands','view-chukyo-stand'),'WEATHER':weatherButtons,'LENGTH':f'{total/1000:.2f}',
        'WALKS':str(sum(r['runs'] for k,r in audit['counts'].items() if k!='Tracks')//2),
        'CLOSE':str(max(r['gap'] for name,r in data.items() if name.startswith(('lap-','pace-')))),
        'GALLERY':gallery,'PERF':perf,'LOGS':records,'VERSION':version,'TRACK':tag('Tracks',12),
        'PATHS':json.dumps(data,ensure_ascii=False,separators=(',',':'))}.items():
    html=html.replace('@'+key+'@',value)
page=root/('中京实跑与机位.html' if version=='3' else f'中京实跑与机位-{version}.html')
page.write_text(html,encoding='utf8')
print(page,len(data),len(html))
