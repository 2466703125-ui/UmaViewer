"""Build an offline, source-sized review. No CDN, image transcoding or HTTP server."""
import csv,json,sys
from pathlib import Path
qa=Path(sys.argv[1])
def rows(f):
    with (qa/f).open(encoding='utf-8-sig') as stream:return list(csv.DictReader(stream))
def item(key,title,caption='',prior=None,pos=0):
    return [key,title,caption,prior,round(pos,2)]
def pic(name):return 'DX11-Front/'+name
groups=[]
views=[]
names="""直道回望主看台
中央正立面
中央马道入口
东西连通前场
东侧室外看台
西侧颁奖区
俯瞰中央坡道
西侧坡道入口
上层连桥
临场步道
草地护栏
西区露天席
东区座椅通道
外窗与檐口
高位全景
西端回转区
上方看马道
草地直线
颁奖区全貌
颁奖草坪
回场区俯瞰
近看颁奖栏杆
西端回场隔间
中央下沉通道
坡道与种植带
西侧门厅外
东侧门厅外
一层入口檐下
边界花箱
西区高位总览
座面与排间
草地修剪方向
中央幕墙分格
上行坡道回望
西区沿看台走道
颁奖区反向视野
黄昏 · 看台全景
雨夜 · 草地直道
降雪 · 西坡道""".splitlines()
for i,name in enumerate(names,1):
    shot=next((qa/'DX11-Front').glob('%02d-*.png'%i)).stem
    caption='沿用原场地的轮廓、高差与入口位置。细部尺度、金属饰面和立面光照为推定复原。'
    if i in (6,19,20,21,22,23,30,36):caption='白栏、深色立柱和鲜花参考 JRA 现场照片。颁奖台、编号棚架及围合尺寸为推定。'
    if i in (3,4,7,8,9,17,24,25,34,39):caption='三条下沉道保留原有地形。可沿相邻斜坡登上连桥，底部的服务门关闭。'
    if i in (12,13,26,27,28,31,35):caption='参考一层室外席照片调整座壳与支撑。门扇为关闭状态，通行测试包含抵近门槛。'
    if i==1:caption='接近所给截图的方向。拖动对比可查看同机位更新前后的游戏原图。'
    if i in (25,34):caption='沿坡面铺设的行人防滑砖、排水边沟和点状导向砖。用实际路面三角形的高度校验了两组上行坡道与三条下沉马道。'
    if i==38:caption='夜间照明与天气联动。玻璃使用环境反射和模拟室内透光。'
    prior='measure/'+shot if i!=34 else None
    views.append(item(pic(shot),name,caption,prior))
groups.append(['临场巡览',views])
main=[r for r in rows('DX11-Front/avatar.csv') if r['run']=='circuit']
profile=[[round(float(r['distance']),1),round(float(r['height']),2)] for r in main[::8]+[main[-1]]]
# Quarter-metre physical samples read from the runtime scene. A moving
# marker uses measured arc length, including repeated visits at one place.
import struct
data=(qa/'DX11-Front/grade.bin').read_bytes()
assert len(data)==1361*341*8
def color(u,n):
    height,clearance=struct.unpack_from('<ff',data,((n-164)*4*1361+u*4)*8)
    if height< -20 or clearance<1.7:return '0'
    if height<-.2:return '1'
    if height<.07:return '2'
    if height<1.1:return '3'
    return '4'
grid=[''.join(color(x,z) for x in range(8,301)) for z in range(246,183,-1)]
trail=[[round(float(r[k]),2) for k in ('distance','u','n')]+[int(r['leg'])] for r in main[::5]+[main[-1]]]
route=[]
titles='东侧广场 上行坡道 高位连桥 西侧下坡 到达广场 前往西马道 西马道下行 西马道返回 前往中央马道 中央马道下行 中央马道返回 前往东马道 东马道下行 东马道返回 横穿前场 折向西区 走近场边 沿护栏前行 回到铺装区 向东穿行 转向场边 沿围栏返回 穿过排队区 回到出发点'.split()
for f in sorted((qa/'DX11-Front').glob('route-*.png')):
    leg=int(f.stem.split('-')[1]);track=[r for r in main if int(r['leg'])==leg]
    r=track[8 if leg==5 else 54]
    h,d=[float(r[k]) for k in ('height','distance')]
    name='第 %d 段 · %s'%(leg,titles[leg-1])
    route.append(item(pic(f.stem),name,'累计 %.1f 米，脚下标高 %.2f 米，当前速度 %s 米/秒。'%(d,h,r['speed']),None,d))
groups.append(['连续实跑',route])
labels={'terrace':'前场横穿','barrier-east':'沿东侧围栏','barrier-west':'沿西侧围栏','seats-east':'东区前排','seats-west':'西区前排','turf':'草地直道','promenade':'前场绕行','east-way':'东侧斜坡','west-way':'西侧斜坡','sky-bridge':'中央连桥','post-east':'东马道','post-centre':'中央马道','post-west':'西马道','winner':'颁奖场地','winner-apron':'颁奖区外侧','winner-line':'颁奖区纵穿','return':'回场通道','service':'西端服务区','rostrum':'颁奖台'}
for i,t in enumerate(('east','middle','west','far'),1):labels['entry-'+t]='看台入口 %02d'%i
for i in range(7):labels['bay-'+str(i+1)]='回场隔间 %02d'%(i+1)
branches=[]
for r in rows('DX11-front-routes.csv')[1:]:
    k=r['route']
    branches.append(item(pic('visit-'+k),labels[k],'往返实跑 %s 米，共 %s 帧。逐帧检查身体、脚底支撑、头部与跟随镜头。'%(r['distance'],r['frames'])))
    if k.startswith('post-'):branches.append(item(pic('bottom-'+k),labels[k]+' · 下段','沿下沉通道跑向关闭的服务门。'))
for i,dest in enumerate(['看台前广场','颁奖区','中央马道'],15):
    branches.append(item('DX11-Levels/travel-'+str(i),'快速到达 · '+dest,'按 V 进入角色探索，使用快速到达面板或按 B 轮换位置。'))
groups.append(['支路检查',branches])
stops=[]
labels={'east-gate':'东马道门','centre-gate':'中央马道门','west-gate':'西马道门','east-chair':'东区座面前缘','west-chair':'西区座面前缘','flower-border':'颁奖区种植床','rostrum-light':'颁奖台灯柱','winner-inner':'原有内栏','winner-post':'新增立柱','east-hand':'东侧扶手','west-hand':'西侧扶手'}
for i,t in enumerate(('east','middle','west','far'),1):labels['door-'+t]='入口门扇 %02d'%i
for i in range(8):labels['divider-'+str(i+1)]='隔间端部 %02d'%(i+1)
for k,name in (('east','东'),('main','中央'),('west','西')):
    for j,l in (('left','左'),('right','右')):labels[k+'-'+j]=name+'马道'+l+'墙'
for r in rows('DX11-Front/push.csv'):
    k=r['case']
    stops.append(item(pic('stop-'+k),labels[k],'持续前进 125 帧，实际行进 %s 米，最后 13 帧累计位移 %s 米。'%(r['advance'],r['drift'])))
groups.append(['抵近停步',stops])
perf=[]
labels={'upper-concourse':'上层通道','upper-walk':'上层行进','upper-pan':'上层转动镜头','turf-follow':'草地跟跑','turf-orbit':'草地环绕','gallery':'遛马环廊','approach':'正门引道','food-walk':'美食街行进','sixth-room':'中央团体室','east-foyer':'东电梯厅','west-foyer':'西电梯厅','east-walk':'东翼行进','west-walk':'西翼行进'}
labels.update({'front-field':'直道看向看台','front-walk':'沿前场跑动','front-podium':'颁奖区','front-chute':'马道下行'})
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
assert verified['DX11-Front']['samples']>=40000
page="""<!doctype html>
<html lang="zh-CN"><meta charset="UTF-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>阪神竞马场 · 看台外场</title>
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
#plan{display:block;cursor:crosshair;width:100%;border-radius:6px;margin:6px 0}#plot{margin-top:12px}
@media(max-width:950px){body{padding:16px}main{display:flex;flex-direction:column;gap:12px}aside section{display:flex;max-height:55px}aside button{width:auto}nav button{font-size:14px;padding:8px}.micro{display:none}h2{font-size:18px}}
</style>
<header><div><small>HANSHIN　/　TRACKSIDE　　 2026.12</small><h1>阪神竞马场　临赛道看台与前场</h1></div><nav></nav></header>
<div class="top"><span class="stat">Unity 实机　·　2560 × 1440　·　左右键切换，点击画面查看原图</span><span class="stat">3 条下沉道　 /　 7 个回场隔间　 /　 24 段连续路线</span></div>
<main><aside><div class="micro" id="ordinal"></div><section></section></aside>
<article><figure><a target="_blank" id="source"><img id="now"></a><img id="old" hidden><div id="divider" hidden></div></figure>
<div class="top"><h2></h2><div class="controls"><button id="prev" aria-label="上一项">←</button><button id="next" aria-label="下一项">→</button></div></div>
<p></p><div class="controls" id="actions"><button id="diff">拖动对比</button><button id="api">查看 DX12</button><span class="compare" hidden>调整前<input aria-label="前后画面分界" type="range" value="50">本版</span></div>
<div id="plot" hidden><span class="stat">实跑平面轨迹　·　点击路线定位，重叠处重复点击切换往返方向</span><canvas id="plan" aria-label="看台前广场与三条下沉通道的实跑轨迹" width="1172" height="252"></canvas><svg viewBox="0 0 1000 80" preserveAspectRatio="none"></svg><span class="stat">标高 −2.44 至 2.79 米　 ·　 沿横轴点击跳到就近实跑画面</span></div></article></main>
<footer>核验记录
<a href="DX11-Front/avatar.csv">逐帧坐标</a><a href="DX11-Front/push.csv">角色抵近</a><a href="DX11-Front/stride.csv">步长与体型</a><a href="DX11-Front/contacts.csv">实体接触</a><a href="Timings.csv">帧时</a>__REPEAT__
<a href="HANSHIN_FRONT_20261226.md">依据与局限</a></footer>
<script id="data" type="application/json">__DATA__</script>
<script>
const $=s=>document.querySelector(s),{groups,profile,grid,trail}=JSON.parse($('#data').textContent);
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
function plan(d){
 const canvas=$('#plan'),ctx=canvas.getContext('2d');
 ctx.save();ctx.scale(4,4);
 const colors=['#0b2022','#213846','#2a4743','#3c5650','#52665a'];
 grid.forEach((row,y)=>{for(let x=0;x<row.length;x++){ctx.fillStyle=colors[Number(row[x])];ctx.fillRect(x,y,1,1)}});
 const xy=p=>[p[1]-7.5,246.5-p[2]];
 ctx.lineJoin='round';ctx.lineCap='round';
 function stroke(points,width,color){
    ctx.beginPath();points.forEach((p,i)=>i?ctx.lineTo(...xy(p)):ctx.moveTo(...xy(p)));
    ctx.lineWidth=width;ctx.strokeStyle=color;ctx.stroke();
 }
 stroke(trail,1.45,'#091a1b');stroke(trail,.74,'#9ce6bd');
 stroke(trail.filter(p=>p[3]===at+1),1.04,'#ffc777');
 const r=trail.reduce((a,p)=>Math.abs(p[0]-d)<Math.abs(a[0]-d)?p:a);
 ctx.beginPath();ctx.arc(...xy(r),1.73,0,Math.PI*2);ctx.fillStyle='#fff3c7';ctx.fill();
 ctx.lineWidth=.43;ctx.strokeStyle='#081a16';ctx.stroke();
 ctx.font='3px "Microsoft YaHei UI", sans-serif';ctx.fillStyle='#f1efdd';
 ctx.fillText('东侧看台',8,8);ctx.fillText('西侧看台',260,8);ctx.fillText('颁奖区',247,55);
 ctx.fillStyle='#c5d8ce';ctx.fillText('20 m',9,55);ctx.fillRect(9,57,20,.5);
 ctx.restore();
 canvas.onclick=e=>{
   const rect=canvas.getBoundingClientRect(),x=(e.clientX-rect.left)/rect.width*293,y=(e.clientY-rect.top)/rect.height*63;
   const near=trail.map(p=>[Math.hypot(x-xy(p)[0],y-xy(p)[1]),p[3]-1]);
   const best=Math.min(...near.map(p=>p[0]));
   const hits=[...new Set(near.filter(a=>a[0]<best+.85).map(a=>a[1]))];
   choose(hits.find(i=>i>at)??hits[0]);
 };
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
  plan(v[4]);
  const max=profile[profile.length-1][0],xy=p=>(p[0]*1000/max).toFixed(2)+','+(42-p[1]*12).toFixed(2);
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
(qa/'阪神看台外场.html').write_text(page.replace('__REPEAT__','<a href="RepeatTimings.csv">复测帧时</a>' if repeat else '').replace('__DATA__',json.dumps(dict(groups=groups,profile=profile,grid=grid,trail=trail),ensure_ascii=False,separators=(',',':'))),encoding='utf8')
print([(g[0],len(g[1])) for g in groups])
