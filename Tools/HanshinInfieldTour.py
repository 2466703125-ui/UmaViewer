"""Create a portable contact and comparison viewer alongside the archived PNGs."""
import csv,json,sys
from pathlib import Path
qa=Path(sys.argv[1])
def rows(path):
    with (qa/path).open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
def card(name,title,copy='',prev=None,xy=None):
    return dict(src=name,title=title,note=copy,prior=prev,pos=xy)
stats=json.loads((qa/'Verified.json').read_text())
base='DX11-Infield/'
groups=[]
bank=[]
def photo(key,title,description='',prior=None):
    bank.append(card(base+key,title,description,'baseline/'+prior if prior else None))
photo('11-full','阪神全场 · 春季 A 栏','从看台外侧俯看双草圈、砂道、内场障碍环线和斜穿线。点“前后对照”拖动分界线查看本次升级前的相同机位。','11-full')
photo('diagonal','斜穿内场的障碍道','斜穿线连接顺行、逆行两个方向，穿过 5 号绿墙和 6 号竹栅。')
photo('fork','九号岔口','左侧为固定绿篱，右侧留出绕行带。角色已沿这条通道双向跑过。')
for i,t in enumerate(['一弯','对面直道','对面直道西段','外圈三弯','外圈树带','四弯回直道']):
    photo('bend-'+str(i),t,'同机位比较栏杆、修剪纹和远处树丛。','bend-'+str(i))
photo('02-park','计时大屏上方','从大屏上方俯看障碍道。','02-park')
groups.append(['全景与对照',bank])
bank=[]
for k,n in [('inner','草地内圈'),('outer','草地外圈'),('dirt','砂地')]:
    photo(k+'-bend',n+' · 进弯','路面走向由地面三角网格测线确定，曲线和坡度沿用原场。')
    photo(k+'-macro',n+' · 贴地','前景可见草叶分簇和草色变化。' if k!='dirt' else '耙齿、浅蹄痕、松散砂粒。JRA 公布砂垫厚度 9 厘米，表面痕迹为程序生成。')
    photo(k+'-plan',n+' · 曲率与边界')
for i,t in enumerate(['梁面和紧固件','弯道接头','立柱与斜撑','白冠与绿裙'],1):
    photo('rail-%02d'%i,t,'沿用原栏杆的位置。8 个分区各选 2 处，梁、柱、接头从两侧分别接近。')
groups.append(['跑道与围栏',bank])
bank=[]
jumps=json.loads((qa/'Infield.json').read_text())['fences']
markers=[]
for n,x,z,dx,dz,a,b,y,h,depth,width in jumps:
    u=round(x*.95246-z*.30465,2);north=round(x*.30465+z*.95246,2)
    desc=['绿篱','水沟','绿篱','双向绿篱','人工竹栅','升降竹栅','双向绿篱','双向绿篱','岔口绿篱'][n-1]
    note=f'高 {h:.2f} 米，沿跑进方向总深 {depth:.2f} 米。'
    if n==2:note+='水面长 3 米。保留原地面承重，水深为视觉模拟。'
    if n==6:note+='采用重赏赛 1.40 米状态，未实现现场升降。'
    if n==9:note+='外侧另有可通过的绕行带。'
    markers.append([u,north,n])
    bank.append(card(base+f'jump-{n:02d}',f'{n} 号 · '+desc,note,None,[u,north,'jump']))
groups.append(['九处障碍',bank])
bank=[]
for row in rows(base+'jumps.csv'):
    n=int(row['id']);s=int(row['sign'])
    note=f"起跳速度 {float(row['speed'])*3.6:.1f} 公里/时，距障碍中线 {abs(float(row['takeoff'])):.2f} 米起跳，在另一侧 {float(row['landing']):.2f} 米处落地。"
    k=f'flight-{n}-{s}'
    photo(k,f"{n} 号 · "+('反向' if s<0 else '正向')+'飞越',note,'trial-'+k if n in (2,6) else None)
groups.append(['助跑飞越',bank])
bank=[]
for k,n in [('pool','水沟落地侧'),('lashing','竹节和绑绳'),('woodland','树丛与旷地'),('timber','绿篱旁的原生树丛')]:
    note='可对照本轮早期试跑画面。'
    if k=='timber':note+='树后两处起步点位于高绿篱内，保留阻挡并补做可达侧的斜向接近。'
    photo(k,n,note,'trial-'+k)
photo('meadow','内场草甸','570 个地面三角面参与细节渲染，养护道路和训练场地保留原地表。')
photo('orchard','一、二弯内侧','新增树木选点依照场内现有道路和历史绿带的大致疏密，具体树位、树种与高度均为推定。')
photo('north','远端内场')
for j,t in enumerate(['水沟障碍','斜穿竹栅','九号岔口'],21):photo('travel-'+str(j),'快速到达 · '+t,'自由探索中按 B 切换，或直接点选快速到达。')
groups.append(['内场近景',bank])
bank=[]
for k,n in [('outer-bend','外弯'),('dirt-bend','砂道'),('woodland','林下'),('pool','水沟')]:
    for suffix,period in [('','晴天'),('-w1','阴天'),('-w2','雨天'),('-w3','雪天'),('-dusk','黄昏')]:
        photo(k+suffix,n+' · '+period,'固定相机位置，使用原查看器的实时天气与时段系统。')
groups.append(['天气与时段',bank])
locs={}
count={}
# Unity takes the lap image at iteration 12 after entering a leg.
# Keep that actual row, including velocity and measured distance.
def pick(row,loc):
    idx=(row['run'],int(row['leg']))
    count[idx]=count.get(idx,0)+1
    if count[idx]==13:locs[idx]=(loc,row['distance'],row['speed'],int(row['frame'])-1)
traces={}
samples={}
catalog={v['route']:v for v in rows('DX11-infield-routes.csv')}
for r in rows(base+'avatar.csv'):
    name=r['run']
    xy=[float(r['u']),float(r['n'])]
    pick(r,xy)
    if name.startswith(('lap-','pace-')):
        if name.startswith('lap-') and int(r['frame'])%35==1:traces.setdefault(name,[]).append(xy)
        samples.setdefault(name,[]).append([*xy,float(r['distance']),float(r['speed']),float(r['height'])])
bank=[]
for pace,label in [('lap-','慢跑'),('pace-','一档')]:
    bank=[]
    for k,n in [('inner','草地内圈'),('outer','草地外圈'),('dirt','砂地')]:
        key=pace+k
        m=catalog[key]
        standard={'inner':1689.0,'outer':2089.0,'dirt':1517.6}[k]
        for f in sorted((qa/base).glob(key+'-*.png')):
            leg=int(f.stem.split('-')[-1])
            xy,progress,speed,frame=locs[key,leg]
            bank.append(card(base+f.stem,n+' · '+str(leg)+' / '+m['legs'],
                f"拍摄时已跑 {float(progress):,.1f} 米，速度 {float(speed)*3.6:.1f} 公里/时。本条测线全程 {float(m['distance']):,.1f} 米，JRA 标准圈长 {standard:,.1f} 米，差值 {float(m['distance'])-standard:+.1f} 米。橙点标记拍摄时的角色位置。",None,[*xy,'lap-'+k,key,frame]))
        photo('time-'+key,n+' · 跑后计时','记录来自角色实际走过的测试线。测线约在内沿外 5 米，受原网格、取样和过弯轨迹影响。')
    groups.append([label+'全圈',bank])
bank=[]
for j in range(1,10):
    r=catalog['runup-'+str(j)]
    photo('visit-runup-'+str(j),f'{j} 号起跳侧往返',f"往返 {r['distance']} 米，检查地面、身体、头部和镜头。")
groups.append(['障碍前通行',bank])
bank=[]
titles={'bench':'后廊长椅','support':'大屏支柱','east-sill':'东侧窗台','east-pier':'东侧立柱','west-pier':'西侧立柱',
    'west-lamp':'西侧路灯','east-lamp':'东侧路灯','cherry':'樱树花坛','west-bed':'西翼花坛','ring-north':'遛马场北侧花床',
    'ring-south':'遛马场南侧花床','west-canopy':'西翼雨棚立柱'}
push={r['case']:r for r in rows(base+'push.csv')}
trees=[]
for a in rows(base+'roots.csv'):
    x,z=float(a['x']),float(a['z'])
    hit=push['root-'+a['i']]
    trees.append([round(x*.95246-z*.30465,2),round(x*.30465+z*.95246,2),a['i'],hit['advance'],hit['drift'],a['radialStops']])
for name,p in push.items():
    if not (qa/base/('stop-'+name+'.png')).exists():continue
    label=titles.get(name,name.replace('root-','赛道树干 #').replace('TV-','大屏电气柜 #'))
    photo('stop-'+name,label,'持续前进 125 帧，实际推进 '+p['advance']+' 米，末段漂移 '+p['drift']+' 米。')
    bank[-1]['tree']=int(name.split('-')[1]) if name.startswith('root-') else -1
groups.append(['顶撞检查',bank])
bank=[]
cases={v['id']:v for v in rows('DX11-Clearance/cases.csv')}
for key in ['422p','754p','755p','963m']:
    v,a=cases[key],cases['detour'+key]
    dx=float(a['x'])-float(v['x'])
    dz=float(a['z'])-float(v['z'])
    distance=(dx*dx+dz*dz)**.5
    for detour in (False,True):
        for view,label in [('side','侧面'),('exit','落点')]:
            rel='detour'+key if detour else key
            at=cases[rel]
            title=key+(' · 旁侧' if detour else ' · 原位')+' · '+label
            note=f"原栏位有实体墙阻挡。沿栏移动约 {distance:.1f} 米可在旁侧起跳。"
            if detour:note=f"与原栏位相距 {distance:.1f} 米。角色从这里越过，落地后有地面支撑。"
            note+=f" 栏位坐标 X {float(at['x']):.2f}，Z {float(at['z']):.2f} 米。"
            bank.append(card('DX11-Clearance/'+rel+'-'+view,title,note))
groups.append(['四处绕行',bank])
bank=[]
for p in sorted(rows('Timings.csv'),key=lambda r:not r['scene'].startswith(('brush-','dirt-'))):
    name=p['scene']
    title={'brush-bank':'水沟近景','brush-cane':'竹栅近景','brush-fork':'九号岔口','dirt-follow':'砂道跟随','brush-grove':'内场树木','vision-display':'大屏','vision-court':'后庭','vision-bend':'外圈弯道','front-podium':'颁奖区','front-walk':'前场行走',
      'front-field':'看台正面','front-chute':'中央马道','upper-concourse':'上层通道','upper-pan':'上层环视','upper-walk':'上层行走',
      'turf-follow':'草地跟随','turf-orbit':'草地环视','gallery':'长廊','approach':'进场通道','food-walk':'餐饮区行走',
      'sixth-room':'六层大厅','east-foyer':'东翼电梯厅','west-foyer':'西翼电梯厅','east-walk':'东翼行走','west-walk':'西翼行走'}[name]
    bank.append(card('RealtimePerf/current-'+name+'-user',title,
         '真实窗口 · MSAA '+str(stats['msaa'])+'× · '+p['frames']+' 帧 · 平均 '+p['average']+' FPS · 最慢 1% 平均 '+p['low1']+' FPS · P99 '+p['p99']+' ms'))
groups.append(['2K 性能',bank])
for title,g in groups:
    for r in g:
        for key in (r['src'],r['prior']):
            if key:assert (qa/(key+'.png')).is_file(),key
s=stats['DX11-Infield']
page="""<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width">
<title>阪神竞马场 · 2K 实机巡览</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#0a1519;color:#e7eeee;font:15px/1.5 "Segoe UI","Microsoft YaHei",sans-serif}
main{max-width:2030px;padding:24px 3vw 18px;margin:auto}
header,nav,footer,.tools{display:flex;align-items:center;gap:12px;flex-wrap:wrap}
header{justify-content:space-between;padding:4px 0 19px}
h1,h2,p{margin:0}h1{font-size:clamp(21px,2.5vw,38px);letter-spacing:.03em}h2{font-size:20px}
small,.tiny{font:600 12px/1.6 Consolas,monospace;letter-spacing:.12em;color:#b7d5cc}
small{color:#a9e380}.meta{color:#95b8b9}button,a{cursor:pointer;font:inherit;color:inherit;text-decoration:none}
button{border:1px solid #2e474e;background:#14272d;border-radius:7px;padding:7px 12px}
button:disabled{cursor:default;opacity:.4}
button:hover,a:hover{color:#cffaa8;border-color:#85ad8b}
button.on{color:#092421;background:#b9ee90;border-color:transparent}
nav{gap:6px;border-top:1px solid #243940;padding:14px 0}
nav button{border-radius:18px;font-weight:600;padding:6px 15px}
section{display:grid;grid-template-columns:minmax(0,1fr) clamp(220px,19vw,306px);gap:18px}
#stage{width:100%;aspect-ratio:16/9;position:relative;overflow:hidden;background:#030b0e;isolation:isolate;border-radius:10px}
#stage img{position:absolute;width:100%;height:100%;object-fit:contain}
#stage b{display:none;position:absolute;font-size:13px;top:14px;background:#06171ddc;padding:4px 11px;border-radius:5px}
#stage.mix b,#stage.mix input,#stage.mix i{display:block}#stage input{display:none;position:absolute;width:100%;height:100%;inset:0;margin:0;opacity:0;cursor:ew-resize}
#stage i{display:none;position:absolute;top:0;bottom:0;border-left:2px solid #fff;pointer-events:none}
.tools{margin:12px 0 15px;gap:7px}.tools button,.tools a{font-size:14px;padding:6px 11px}
a{border-bottom:1px solid #38585e;color:#a2dcd8}#n{margin-right:auto}#strip{min-height:0;display:grid;grid-template-rows:auto 1fr;gap:10px}
#side{overflow-y:auto;scrollbar-color:#365557 #102228;max-height:calc(41vw + 118px)}
#side button{border:1px solid transparent;display:flex;align-items:center;padding:6px;width:100%;font-size:14px;text-align:left;gap:10px;margin-bottom:4px;background:#101f25}
#side img{width:38%;aspect-ratio:16/9;object-fit:cover;border-radius:4px;background:#0a1519}
#side button.on{color:#c2f998;background:#203930;border-color:#72976f}
p{color:#a6bcbb;max-width:73em;margin:5px 0 0}
#maprow:not([hidden]){display:grid;grid-template-columns:minmax(0,1fr) minmax(228px,32%);align-items:center;gap:20px;margin-top:16px;background:#102328;border-radius:9px;padding:12px 20px}
#map{width:100%;max-height:355px;touch-action:pan-y}
#map.picker{cursor:crosshair}
#legend{color:#c8fa95;margin-bottom:9px}#step{display:block;accent-color:#b9ee90;width:100%;margin:10px 0}
#stats{white-space:pre-line;font-variant-numeric:tabular-nums;font-size:16px;line-height:1.8}
#motion p{font-size:13px;margin-top:9px}
@media(max-width:850px){#maprow:not([hidden]){display:block;padding:9px 14px}#legend{margin-top:8px}}
#pininfo{font-size:14px;color:#b0dfcd}
article{min-width:0}#stage img{inset:0}
button:focus-visible,input:focus-visible{outline:2px solid #b9ee90}
footer{margin-top:22px;border-top:1px solid #2a4146;padding:13px 0;color:#93afae;font-size:13px}
footer .tiny{margin-right:auto}
@media(max-width:790px){main{padding:13px}section{display:block}#side{display:flex;max-height:150px}#side button{display:block;min-width:132px}#side img{width:100%}#strip{margin-top:20px}nav button{font-size:13px;padding:5px 9px}.tools{gap:4px}.tools button{padding:5px 7px}}
</style>
<main><header><div><small>HANSHIN  &nbsp; / &nbsp; 10009 &nbsp; · &nbsp; 2560 × 1440</small>
<h1>阪神竞马场 · 赛道与内场 <span style="font-weight:300;color:#86a5a9">实机巡览</span></h1></div>
<div class="meta">__METRICS__<br>每套图形接口 · 本地角色自动跑测</div></header><nav></nav>
<section><article>
<div id="stage"><img id="live" alt="实机画面"><img hidden id="past" alt="调整前"><b style="left:14px">调整前</b><b style="right:14px">本版</b><i></i><input aria-label="左右拖动查看新旧差异" type="range" min="0" max="100" value="50"></div>
<div class="tools"><button id="prev" aria-label="上一张">←</button><button id="next" aria-label="下一张">→</button><span class="tiny" id="n"></span><button id="compare">前后对照</button><button id="api">DX11</button><a id="orig" target="_blank">2K 原图 ↗</a></div>
<h2></h2><p id="note"></p><div id="maprow" hidden><svg style="display:none" id="map" role="img" aria-label="实跑轨迹与接触测试位置" viewBox="-440 -180 890 505"></svg>
<aside><div class="tiny" id="legend"></div><div id="pininfo" aria-live="polite"></div><div id="motion" hidden>
<input id="step" type="range" min="0" step="1" aria-label="检查整圈中的每个移动步"><output id="stats"></output>
<p>橙点是照片位置，白圈是当前采样。拖动滑块或点击轨迹可查逐步记录。</p></div></aside></div>
</article><div id="strip"><div class="tiny" id="subtitle"></div><div id="side"></div></div></section>
<footer><span class="tiny">BLENDER 5.2 · UNITY 2022.3</span><a href="DX11-infield-routes.csv">实跑统计</a><a href="DX11-Infield/jumps.csv">飞越记录</a><a href="DX11-Infield/push.csv">逐处碰撞</a><a href="DX11-Clearance/cases.csv">围栏绕行</a><a href="Timings.csv">帧时间</a><a href="Antialiasing.csv">抗锯齿抽测</a><a href="Survey/REFERENCE.md">资料与推定</a><a href="Verified.json">核验记录</a></footer></main>
<script>
const hurdles=__HURDLES__,groups=__GROUPS__, traces=__TRACES__, trees=__TREES__, steps=__STEPS__, $=s=>document.querySelector(s)
let page=0, row=0, dual=false, mix=false
const button=(node,t,action)=>{let b=document.createElement('button');b.textContent=t;b.onclick=action;$(node).append(b);return b}
function clip(){let v=$('input').value;$('#past').style.clipPath='inset(0 '+(100-v)+'% 0 0)';$('i').style.left=v+'%'}
$('input').oninput=clip
function pathDraw(pos,tree){
 let map=$('#map'),info=$('#pininfo'),pick=tree>=0
 const interactive=!!(pos&&pos[3])
 $('#maprow').hidden=!pos&&!pick;$('#motion').hidden=!interactive
 $('#legend').textContent=pick?'TREE   /   树干触点':interactive?'RUN   /   角色轨迹':'JUMP   /   场内位置'
 map.style.display=pos||pick?'block':'none';info.textContent=''
 map.classList.toggle('picker',pick||interactive)
 const pts=Object.values(traces).flat().concat(pick?trees:hurdles)
 const xs=pts.map(p=>p[0]),ys=pts.map(p=>-p[1])
 const l=Math.min(...xs)-36,t=Math.min(...ys)-36,w=Math.max(...xs)-l+36,h=Math.max(...ys)-t+36
 map.setAttribute('viewBox',[l,t,w,h].join(' '))
 map.style.aspectRatio=w+'/'+h
 map.onpointerdown=map.onpointermove=map.onclick=null
 if(!pos&&!pick)return
 if(pick){
   let layers=Object.values(traces).map(pts=>'<polyline stroke="#355457" stroke-width="5" fill="none" points="'+pts.map(q=>q[0]+','+(-q[1])).join(' ')+'"/>').join('')
   map.innerHTML=layers+trees.map(([x,y,id])=>'<circle cx="'+x+'" cy="'+(-y)+'" fill="'+(id==tree?'#ffa362':'#ade988')+'" r="'+(id==tree?10:4.5)+'"/>').join('')+'<circle id="cursor" stroke="#fff" stroke-width="2.8" fill="none" r="14"/>'
   const draw=([x,y,id,run,d,stops])=>{
     $('#cursor').setAttribute('cx',x);$('#cursor').setAttribute('cy',-y)
     info.textContent='图中橙点为当前树干。移动指针查看其他树干的实测值。  #'+id+'  ·  '+stops+' / 4 方向挡停  ·  推进 '+run+' 米  ·  漂移 '+d+' 米'
   }
   draw(trees[tree])
   map.onpointerdown=map.onpointermove=e=>{
     const p=new DOMPoint(e.clientX,e.clientY).matrixTransform(map.getScreenCTM().inverse())
     const dist=([x,y])=>Math.hypot(x-p.x,y+p.y)
     draw(trees.reduce((a,b)=>dist(a)<dist(b)?a:b))
   }
   return
 }
 map.innerHTML=Object.entries(traces).sort(([a],[b])=>Number(a===pos[2])-Number(b===pos[2])).map(([k,line])=>'<polyline fill="none" stroke="'+(k===pos[2]?'#c8fa95':'#476065')+'" stroke-width="5" points="'+line.map(q=>q[0]+','+(-q[1])).join(' ')+'"/>').join('')+'<circle r="15" fill="#ec9c55" stroke="#fff" stroke-width="4" cx="'+pos[0]+'" cy="'+(-pos[1])+'"/>'
 if(interactive){
   const line=steps[pos[3]],slider=$('#step')
   slider.max=line.length-1
   map.innerHTML+='<circle id="step-cursor" fill="none" stroke="#fff" stroke-width="3" r="20"/>'
   const draw=i=>{
      const [x,y,dist,speed,alt]=line[i],c=$('#step-cursor')
      slider.value=i
      c.setAttribute('cx',x);c.setAttribute('cy',-y)
      info.textContent='第 '+(i+1).toLocaleString()+' / '+line.length.toLocaleString()+' 步'
      $('#stats').textContent='已跑  '+dist.toFixed(2)+' m\\n速度  '+(speed*3.6).toFixed(1)+' km/h\\n相对起点高度  '+(alt-line[0][4]).toFixed(3)+' m'
   }
   slider.oninput=()=>draw(Number(slider.value))
   map.onpointerdown=e=>{
      const p=new DOMPoint(e.clientX,e.clientY).matrixTransform(map.getScreenCTM().inverse())
      let best=Infinity,index=0
      for(let k=0;k<line.length;k++){
        const v=line[k],d=(p.x-v[0])**2+(p.y+v[1])**2
        if(d<best){best=d;index=k}
      }
      draw(index)
   }
   draw(pos[4])
 }
 if(pos[2]==='jump'){
   map.innerHTML+=hurdles.map(([x,y,id])=>'<g data-slot="'+(id-1)+'" style="cursor:pointer"><circle r="17" cx="'+x+'" cy="'+(-y)+'" fill="'+(x===pos[0]?'#ffaf67':'#a4cabc')+'"/><text x="'+x+'" y="'+(7-y)+'" font-weight="bold" font-size="21" fill="#0b2921" text-anchor="middle">'+id+'</text></g>').join('')
   info.textContent='点击数字切换障碍。点位按 Unity 实测坐标绘制。'
   map.onclick=e=>{const g=e.target.closest('[data-slot]');if(g)choose(Number(g.dataset.slot))}
 }
}
function choose(i){
 const rows=groups[page][1];row=(i+rows.length)%rows.length
 const r=rows[row],can=r.src.startsWith('DX11-'),present=dual&&can
 const url=(present?r.src.replace('DX11-','DX12-'):r.src)+'.png'
 $('#api').disabled=!can;$('#api').textContent=present?'DX12':'DX11'
 $('#compare').disabled=!r.prior
 const on=mix&&!!r.prior;$('#compare').classList.toggle('on',on)
 $('#stage').classList.toggle('mix',on);$('#past').hidden=!on
 document.body.dataset.ready='false'
 const live=$('#live'),old=$('#past')
 const ready=()=>document.body.dataset.ready=live.complete&&live.naturalWidth===2560&&(!on||old.complete&&old.naturalWidth===2560)?'true':'false'
 live.onload=old.onload=ready;live.src=url;$('#orig').href=url
 if(on){old.src=r.prior+'.png';clip()}
 $('#n').textContent=(row+1)+' / '+rows.length
 $('h2').textContent=r.title;$('#note').textContent=r.note+(on?' 左右拖动分界线可核对同机位细节。':'')
 pathDraw(r.pos,r.tree)
 let buttons=$('#side').children
 Array.from(buttons).forEach((b,k)=>b.classList.toggle('on',k===row))
 buttons[row].scrollIntoView({block:'nearest',inline:'nearest'})
 history.replaceState(null,'','#'+[page,row,+dual,+mix].join('-'))
 requestAnimationFrame(ready)
}
function change(i,j=0){
 page=i;$('#side').textContent=''
 Array.from($('nav').children).forEach((b,k)=>b.classList.toggle('on',k===page))
 $('#subtitle').textContent='INDEX   /   '+groups[page][0]
 groups[page][1].forEach((v,k)=>{
   let b=button('#side',v.title,()=>choose(k)),pic=new Image()
   pic.alt='';pic.loading='lazy';pic.src=v.src+'.png';b.prepend(pic)
 })
 choose(j)
}
groups.forEach(([name],k)=>button('nav',name,()=>change(k)))
$('#compare').onclick=()=>{mix=!mix;choose(row)}
$('#api').onclick=()=>{dual=!dual;choose(row)}
$('#prev').onclick=()=>choose(row-1);$('#next').onclick=()=>choose(row+1)
document.onkeydown=e=>{if(e.target.tagName!=='INPUT'&&['ArrowLeft','ArrowRight'].includes(e.key)){e.preventDefault();choose(row+(e.key==='ArrowRight'?1:-1))}}
let [g=0,r=0,d=0,m=0]=location.hash.slice(1).split('-').map(Number);dual=!!d;mix=!!m;change(groups[g]?g:0,Number.isFinite(r)?r:0)
</script></html>"""
def dump(v):return json.dumps(v,ensure_ascii=False,separators=(',',':'))
page=page.replace('__METRICS__',f"{s['runs']} 条路线 &nbsp; / &nbsp; {s['distance']/1000:.2f} 公里 &nbsp; / &nbsp; {s['presses']} 次顶撞").replace('__HURDLES__',dump(markers)).replace('__GROUPS__',dump(groups)).replace('__TRACES__',dump(traces)).replace('__TREES__',dump(trees)).replace('__STEPS__',dump(samples))
(qa/'阪神赛道与内场.html').write_text(page,encoding='utf8')
print('Tour',[(k,len(g)) for k,g in groups])
