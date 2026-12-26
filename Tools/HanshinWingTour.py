"""Build an offline, source-sized review. No CDN, image transcoding or HTTP server."""
import csv,json,sys
from pathlib import Path
qa=Path(sys.argv[1])
def rows(f):
    with (qa/f).open(encoding='utf-8-sig') as stream:return list(csv.DictReader(stream))
def item(key,title,caption='',prior=None,pos=0):
    return [key,title,caption,prior,round(pos,2)]
def side(k):return ('东翼' if k[0]=='E' else '西翼')+k[1]+' 层'
def pic(name):return 'DX11-Wings/'+name
groups=[]
views=[]
names="""东翼二层 · 电梯厅
西翼四层 · 电梯厅
东翼二层 · 坐席餐饮区
东翼三层 · 室内观赛席
一层 · 终端至中央厅
西翼五层 · 长廊
西翼六层 · 团体室
四层 · 拉丝门扇与操控板
东翼一层 · 折返楼梯
三层 · 中央美食街
二层 · 问讯厅通向两翼
西翼四层 · 临窗休息区
三层 · 西翼后廊
一层 · 西翼售票区
二层 · 西翼餐饮区
二层 · 中央横向门洞
东翼二层 · 雨夜
西翼五层 · 夜间通道
东翼四层 · 后廊
西翼五层 · 临窗桌席
东翼二层 · 内侧窗
西翼三至四层 · 折返平台
西翼四层 · 黄昏
东翼三层 · 雪天
二层 · 东翼前排视线
二层 · 西翼前排视线
三层 · 东翼前排视线
二层 · 穿过中央楼板
三层 · 西翼后排视线
三层 · 座席错层入口""".splitlines()
for i,name in enumerate(names,1):
    shot=next((qa/'DX11-Wings').glob('%02d-*.png'%i)).stem
    caption='灯具位置与墙体来自模型。商铺、家具、装饰和部分标识属于推定复原。'
    if i in (1,2,8,17,23):caption='实体门扇与门槛。电梯关闭，沿东西楼梯可步行至其他楼层。'
    if i in (21,25,26,27,29,30):caption='模拟视点。二、三层使用分级坐席，部分低视线仍会受栏杆、窗框或前方站立区域影响。'
    prior=('shape/'+shot if i<19 and i!=16 else ('glass/'+shot if i in (21,25,26,27) else None))
    views.append(item(pic(shot),name,caption,prior))
groups.append(['室内巡览',views])
main=[r for r in rows('DX11-Wings/avatar.csv') if r['run']=='circuit']
profile=[[round(float(r['distance']),1),round(float(r['height']),2)] for r in main[::15]+[main[-1]]]
route=[]
for f in sorted((qa/'DX11-Wings').glob('route-*.png')):
    leg=int(f.stem.split('-')[1]);track=[r for r in main if int(r['leg'])==leg]
    r=track[54]
    u,h,d=[float(r[k]) for k in ('u','height','distance')]
    title=('东翼' if u<170 else '西翼')+('楼梯' if float(track[-1]['n'])>249 else '电梯厅')
    name='第 %d 段 · %s'%(leg,title)
    route.append(item(pic(f.stem),name,'累计 %.1f 米，脚下标高 %.2f 米，当前速度 %s 米/秒。下方曲线为实跑路线的脚下标高。'%(d,h,r['speed']),None,d))
groups.append(['连续实跑',route])
branches=[]
for f in sorted((qa/'DX11-Wings').glob('visit-*.png')):
    k=f.stem[6:]
    title='二层 · 正门服务厅' if k=='gate' else side(k)+' · '+{'back':'后廊','counter':'柜台','row':'观赛排间','tier':'看台侧阶','seats':'窗边通道','lounge':'休息室'}[k[3:]]
    branches.append(item(pic(f.stem),title,'独立支路实跑。从主通道进入，沿来路折返。'))
for f in sorted((qa/'DX11-Wings').glob('between-*.png')):
    branches.insert(0,item(pic(f.stem),side(f.stem[8:])+' · 穿行排间','座席前后排之间，沿踏面真实跑动的第三人称画面。'))
for i,dest in enumerate(['东电梯厅','西电梯厅','西翼坐席'],12):
    branches.append(item(pic('travel-'+str(i)),'快速到达 · '+dest,'按 V 进入角色探索，使用快速到达面板或按 B 轮换位置。'))
groups.append(['支路检查',branches])
stops=[]
for r in rows('DX11-Wings/push.csv'):
    k=r['case']
    if not (qa/(pic('stop-'+k)+'.png')).exists():continue
    title=side(k)+' · '+{'L':'左侧门扇','R':'右侧门扇','seat':'看台前沿','counter':'餐饮柜台'}[k[3:]]
    stops.append(item(pic('stop-'+k),title,'持续前进 125 帧，实际行进 %s 米，最后 13 帧累计位移 %s 米。'%(r['advance'],r['drift'])))
groups.append(['抵近停步',stops])
perf=[]
labels={'upper-concourse':'上层通道','upper-walk':'上层行进','upper-pan':'上层转动镜头','turf-follow':'草地跟跑','turf-orbit':'草地环绕','gallery':'遛马环廊','approach':'正门引道','food-walk':'美食街行进','sixth-room':'中央团体室','east-foyer':'东电梯厅','west-foyer':'西电梯厅','east-walk':'东翼行进','west-walk':'西翼行进'}
repeat={r['scene']:r for r in rows('RepeatTimings.csv')} if (qa/'RepeatTimings.csv').exists() else {}
def report(s):
    return '平均 %s FPS　1%% 低帧率 %s FPS　最慢帧 %.2f ms'%(s['average'],s['low1'],float(s['max']))
for row in rows('Timings.csv'):
    k=row['scene']
    detail='DX11　/　60 FPS 上限　/　4.5 秒　'+report(row)
    if repeat:detail+='\n相同配置　/　8 秒复测　'+report(repeat[k])
    perf.append(item('RealtimePerf/current-'+k+'-user',labels[k],detail))
groups.append(['2K 性能',perf[-4:]+perf[:-4]])
for name,group in groups:
    for r in group:
        for f in (r[0],r[3]):
            if f:
                assert (qa/(f+'.png')).is_file(),f
                if f.startswith('DX11-'):assert (qa/(f.replace('DX11-','DX12-')+'.png')).is_file(),f
verified=json.loads((qa/'Verified.json').read_text())
assert verified['DX11']['samples']>=72000
page="""<!doctype html>
<html lang="zh-CN"><meta charset="UTF-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>阪神竞马场 · 两翼实走</title>
<style>
:root{--ink:#e8eeea;--jade:#afe6be;--brass:#d2ae74;--line:#29423d}
*{box-sizing:border-box}
body{margin:0 auto;max-width:1820px;padding:22px 3vw 35px;color:var(--ink);background:#0c1d1d;font:15px/1.56 "Microsoft YaHei UI",sans-serif}
header,nav,.controls,.top,footer,.compare{display:flex;gap:8px;align-items:center;flex-wrap:wrap}header,.top{justify-content:space-between}
small,.micro{font:13px/1.6 Consolas,monospace;letter-spacing:.09em;color:var(--brass)}
h1{font-size:clamp(23px,2vw,38px);letter-spacing:.03em;margin:5px 0 15px}h2{margin:0;font-size:22px}
nav button,button,a{color:#c3d2ce;background:#1c3231;border:none;border-radius:5px;font:inherit;cursor:pointer;padding:9px 15px;text-decoration:none}
button:hover,button:focus-visible,a:hover{background:#32514b;color:white}
button.active{background:var(--jade);color:#0c2521}
main{display:grid;grid-template-columns:minmax(207px,17.6vw) 1fr;gap:22px;margin-top:17px;padding:17px 0;border-block:1px solid var(--line)}
aside{display:flex;flex-direction:column;min-height:0}
aside section{overflow:auto;scrollbar-width:thin;scrollbar-color:#43605a #132727;max-height:min(67vh,56vw);margin-top:10px}
aside button{display:block;padding:9px 10px;background:transparent;width:100%;text-align:left;font-size:14px;margin:0 0 3px;white-space:nowrap}
aside b{font:12px Consolas;opacity:.74;margin-right:12px}
article{min-width:0}.micro{border-bottom:1px solid var(--line);padding-bottom:8px}figure{position:relative;overflow:hidden;margin:0 0 12px;border-radius:6px;background:#061212;aspect-ratio:16/9}
figure img{width:100%;height:100%;object-fit:contain;position:absolute;inset:0}figure a{display:block;position:absolute;inset:0;padding:0;cursor:zoom-in}
#old{pointer-events:none}#divider{width:2px;position:absolute;inset:0 auto 0 50%;background:#fbffef;pointer-events:none}
[hidden]{display:none!important}p{margin:5px 0 9px;color:#b9cfca;white-space:pre-line}.compare{max-width:500px;color:#a6beb6;font-size:14px}input{flex:1;accent-color:var(--jade)}
.controls button{padding:6px 14px}.top{align-items:flex-start}footer{margin-top:12px;color:#a3b8af;font-size:13px}footer a{background:transparent;color:var(--jade);text-decoration:underline;padding:4px 7px}svg{width:100%;height:78px;display:block;background:#132929;border-radius:6px;cursor:pointer}.stat{color:#93b6ae;font-size:13px}
@media(max-width:950px){body{padding:16px}main{display:flex;flex-direction:column;gap:12px}aside section{display:flex;max-height:55px}aside button{width:auto}nav button{font-size:14px;padding:8px}.micro{display:none}h2{font-size:18px}}
</style>
<header><div><small>HANSHIN　/　STAND WALK　　 2026.12</small><h1>阪神竞马场　东西两翼与电梯厅</h1></div><nav></nav></header>
<div class="top"><span class="stat">Unity 实机　·　2560 × 1440　·　左右键切换，点击画面查看原图</span><span class="stat">1–6 层　 /　 12 处电梯厅　 /　 179 段连续路线</span></div>
<main><aside><div class="micro" id="ordinal"></div><section></section></aside>
<article><figure><a target="_blank" id="source"><img id="now"></a><img id="old" hidden><div id="divider" hidden></div></figure>
<div class="top"><h2></h2><div class="controls"><button id="prev" aria-label="上一项">←</button><button id="next" aria-label="下一项">→</button></div></div>
<p></p><div class="controls" id="actions"><button id="diff">拖动对比</button><button id="api">查看 DX12</button><span class="compare" hidden>调整前<input aria-label="前后画面分界" type="range" value="50">本版</span></div>
<div id="plot" hidden><svg viewBox="0 0 1000 80" preserveAspectRatio="none"></svg><span class="stat">标高 0 至 25.85 米　 ·　 沿横轴点击跳到就近实跑画面</span></div></article></main>
<footer>核验记录
<a href="DX11-Wings/avatar.csv">逐帧坐标</a><a href="DX11-Wings/push.csv">角色抵近</a><a href="DX11-Wings/stride.csv">步长与体型</a><a href="DX11-Wings/contacts.csv">实体接触</a><a href="Timings.csv">帧时</a>__REPEAT__
<a href="HANSHIN_WINGS_20261226.md">依据与局限</a></footer>
<script id="data" type="application/json">__DATA__</script>
<script>
const $=s=>document.querySelector(s),{groups,profile}=JSON.parse($('#data').textContent);
let [tab,at,compare,alt]=location.hash.slice(1).split('-').map(Number);
tab=groups[tab]?tab:0;at=groups[tab][1][at]?at:0;
function button(p,title,fn){const b=document.createElement('button');p.append(b);b.innerHTML=title;b.onclick=fn;return b}
function active(p,i){[...p.children].forEach((b,j)=>b.classList.toggle('active',j===i))}
function choose(i){at=(i+groups[tab][1].length)%groups[tab][1].length;compare=0;draw()}
const slider=$('input');
function split(){$('#old').style.clipPath='inset(0 '+(100-slider.value)+'% 0 0)';$('#divider').style.left=slider.value+'%'}
slider.oninput=split;
function list(){
 $('section').replaceChildren();
 groups[tab][1].forEach((p,i)=>button($('section'),'<b>'+String(i+1).padStart(2,'0')+'</b>'+p[1],()=>choose(i)));
}
function draw(){
 const rows=groups[tab][1],v=rows[at],can=v[0].startsWith('DX11-');
 compare=Boolean(compare&&v[3]);alt=Boolean(can&&alt);
 document.body.dataset.ready='false';
 const src=(alt?v[0].replace('DX11-','DX12-'):v[0])+'.png';
 $('#now').alt=v[1];$('#now').src=src;$('#source').href=src;
 $('#old').hidden=$('#divider').hidden=$('.compare').hidden=!compare;
 if(compare){$('#old').src=v[3]+'.png';split()}
 $('#diff').hidden=!v[3];$('#diff').textContent=compare?'只看本版':'拖动对比';
 $('#api').hidden=!can;$('#api').textContent=alt?'查看 DX11':'查看 DX12';
 $('#ordinal').textContent=(alt?'DX12':'DX11')+'    /    '+(at+1)+'  OF  '+rows.length;
 $('h2').textContent=v[1];$('p').textContent=v[2];
 active($('nav'),tab);active($('section'),at);
 const anchor=$('section').children[at];
 const parent=$('section');
 if(innerWidth>950)parent.scrollTop=Math.max(0,anchor.offsetTop-parent.offsetTop-parent.clientHeight*.48);
 else parent.scrollLeft=anchor.offsetLeft-parent.offsetLeft-10;
 const chart=$('#plot');chart.hidden=tab!==1;
 if(!chart.hidden){
  const max=profile[profile.length-1][0],xy=p=>(p[0]*1000/max).toFixed(2)+','+(71-p[1]*2.35).toFixed(2);
  $('svg').innerHTML='<polyline stroke="#9fdbb6" fill="none" stroke-width="2" points="'+profile.map(xy).join(' ')+'"/><path stroke="#f9c879" stroke-width="3" d="M'+v[4]*1000/max+' 0v80"/>';
  $('svg').onclick=e=>{const goal=(e.clientX-$('svg').getBoundingClientRect().left)*max/$('svg').clientWidth;choose(rows.reduce((j,v,i)=>Math.abs(v[4]-goal)<Math.abs(rows[j][4]-goal)?i:j,0))};
 }
 history.replaceState(null,'','#'+[tab,at,+compare,+alt].join('-'));
 const shown=compare?[$('#now'),$('#old')]:[$('#now')];
 function loaded(){
  document.body.dataset.ready=String(shown.every(img=>img.complete&&img.naturalWidth===2560&&img.naturalHeight===1440));
 }
 $('#old').onload=null;
 shown.forEach(img=>img.onload=loaded);loaded();
}
groups.forEach((g,i)=>button($('nav'),g[0],()=>{tab=i;at=compare=0;list();draw()}));
$('#next').onclick=()=>choose(at+1);$('#prev').onclick=()=>choose(at-1);
$('#diff').onclick=()=>{compare=!compare;draw()};$('#api').onclick=()=>{alt=!alt;draw()};
document.onkeydown=e=>{if(e.target!==slider&&['ArrowLeft','ArrowRight'].includes(e.key))choose(at+(e.key==='ArrowLeft'?-1:1))};
list();draw();
</script></html>"""
(qa/'阪神两翼实走.html').write_text(page.replace('__REPEAT__','<a href="RepeatTimings.csv">复测帧时</a>' if repeat else '').replace('__DATA__',json.dumps(dict(groups=groups,profile=profile),ensure_ascii=False,separators=(',',':'))),encoding='utf8')
print([(g[0],len(g[1])) for g in groups])
