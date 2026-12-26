"""Create a portable contact and comparison viewer alongside the archived PNGs."""
import csv,json,sys
from pathlib import Path
qa=Path(sys.argv[1])
def rows(path):
    with (qa/path).open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
def card(name,title,copy='',prev=None,xy=None):
    return dict(src=name,title=title,note=copy,prior=prev,pos=xy)
stats=json.loads((qa/'Verified.json').read_text())
base='DX11-Vision/'
groups=[]
bank=[]
def photo(key,title,description='',prior=None):
    bank.append(card(base+key,title,description,'baseline/'+prior if prior else None))
photo('selected-2600','场内计时大屏','选择器已设为草地外圈 2600 米。屏上显示本地训练数据，未接比赛转播。按 V 开始探索，用 B 切换到计时大屏。')
photo('01-board','大屏正面','依据 JRA 公布的尺寸，显示区宽 46.4 米、高 11.2 米。前后使用同一机位。','01-board')
photo('02-park','屏幕上方俯视','保留原屏幕基座和场内动线。','02-park')
photo('03-rack','钢架与检修层','背架、设备基础和走道根据现有场地推定。','03-rack')
photo('17-equipment','地面电气柜','四组电气柜有实体侧板、散热格栅和出线管。')
photo('18-gantry','检修平台','外部维护层供摄影观察。登高笼梯未接入角色攀爬。')
photo('10-night','雨夜显示','保留屏幕自发光。')
photo('19-long','从观众席回望')
photo('selected-2000','内圈 2000 米')
photo('selected-3200','两圈共用的 3200 米')
for k,n in [('inner','草地内圈'),('outer','草地外圈'),('dirt','砂地')]:
    photo('time-lap-'+k,n+'跑后计时','大屏采集已完成的移动量和最近三个百米耗时。末段截图保留跑动时的速度。')
groups.append(['大屏',bank])
bank=[]
for k,title in [('11-full','全场俯视'),('04-rear','主看台背面'),('06-east','东翼立面'),('12-portal','东侧入口'),('05-west','西侧坡道与膜棚'),('13-sill','后廊窗台与铭牌'),('14-promenade','西翼步道'),('09-paddock','遛马场外缘'),('15-cherry','树下花坛'),('16-lawn','遛马场中央植栽'),('20-paddock','环形观景区'),('21-sunset','傍晚的后庭'),('22-rain','夜雨中的廊灯')]:
    old=k if k in {'04-rear','05-west','06-east','09-paddock'} else None
    photo(k,title,'位置以现有场地为准。外立面分格和种植配置为推定。',old)
for i,where in enumerate(['一弯','对面直道东段','对面直道西段','外圈三弯','外圈树带','四弯回直道']):
    bank.append(card(base+'bend-'+str(i),where,'与本次调整前的相同机位比较。','track/bend-'+str(i)))
groups.append(['全场',bank])
bank=[]
for place,label in [('station','仁川站口'),('bridge','有顶长廊'),('hall','二层大厅'),('apron','露天对照')]:
    for idx in [2,1,0,3]:
        r=next(x for x in rows('DX11-skin.csv') if x['place']==place and int(x['weather'])==idx)
        name='face-'+place+str(idx)
        note='同机位脸颊固定区域的像素亮度，0 至 255。修正前 '+r['oldY']+'，修正后 '+r['newY']+'。'
        photo(name,label+' · '+['晴','阴','雨','雪'][idx],note,name)
    photo('rain-'+place,label+' · 雨天全身','保持原角色的材质和表情。','rain-'+place)
groups.append(['面部光照',bank])
locs={}
count={}
# Unity takes the lap image at iteration 12 after entering a leg.
# Keep that actual row, including velocity and measured distance.
def pick(row,loc):
    idx=(row['run'],int(row['leg']))
    count[idx]=count.get(idx,0)+1
    if count[idx]==13:locs[idx]=(loc,row['distance'],row['speed'])
traces={}
catalog={v['route']:v for v in rows('DX11-vision-routes.csv')}
for r in rows(base+'avatar.csv'):
    name=r['run']
    xy=[float(r['u']),float(r['n'])]
    pick(r,xy)
    if name.startswith('lap-') and int(r['frame'])%35==1:
        traces.setdefault(name,[]).append(xy)
bank=[]
for k,n in [('inner','草地内圈'),('outer','草地外圈'),('dirt','砂地')]:
    key='lap-'+k
    m=catalog[key]
    for f in sorted((qa/base).glob(key+'-*.png')):
        leg=int(f.stem.split('-')[-1])
        xy,progress,speed=locs[key,leg]
        bank.append(card(base+f.stem,n+' · '+str(leg)+' / '+m['legs'],
          f"拍摄时已跑 {float(progress):,.1f} 米，速度 {float(speed)*3.6:.1f} 公里/时。本次测线全程 {float(m['distance']):,.1f} 米。橙点标记当前帧位置。",None,[*xy,key]))
groups.append(['整圈实跑',bank])
bank=[]
visits=['后庭长廊','东侧窗台','西侧窗台','西翼外场','花园绕行','花床内侧','遛马场中线','西侧树下','东侧廊前','西侧门洞','东侧门洞','大屏前侧','大屏后侧','大屏外缘']
for (k,v),label in zip(list(catalog.items())[3:],visits):
    photo('visit-'+k,label,'往返 '+v['distance']+' 米，记录 '+v['frames']+' 帧，检查支撑、身体、头部和跟随视线。')
for j,n in enumerate(['计时大屏','看台后庭','外圈弯道'],18):photo('travel-'+str(j),'快速到达 · '+n)
groups.append(['分区实跑',bank])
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
for p in sorted(rows('Timings.csv'),key=lambda r:not r['scene'].startswith('vision-')):
    name=p['scene']
    title={'vision-display':'大屏','vision-court':'后庭','vision-bend':'外圈弯道','front-podium':'颁奖区','front-walk':'前场行走',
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
s=stats['DX11-Vision']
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
p{color:#a6bcbb;max-width:73em;margin:5px 0 0}#map{width:100%;height:210px;max-width:100%;margin-top:12px;background:#102328;border-radius:9px}
#map.picker{height:auto;max-height:355px;cursor:crosshair;touch-action:pan-y}
#pininfo{font-size:14px;color:#b0dfcd}
article{min-width:0}#stage img{inset:0}
button:focus-visible,input:focus-visible{outline:2px solid #b9ee90}
footer{margin-top:22px;border-top:1px solid #2a4146;padding:13px 0;color:#93afae;font-size:13px}
footer .tiny{margin-right:auto}
@media(max-width:790px){main{padding:13px}section{display:block}#side{display:flex;max-height:150px}#side button{display:block;min-width:132px}#side img{width:100%}#strip{margin-top:20px}nav button{font-size:13px;padding:5px 9px}.tools{gap:4px}.tools button{padding:5px 7px}}
</style>
<main><header><div><small>HANSHIN  &nbsp; / &nbsp; 10009 &nbsp; · &nbsp; 2560 × 1440</small>
<h1>阪神竞马场 <span style="font-weight:300;color:#86a5a9">实机巡览</span></h1></div>
<div class="meta">__METRICS__<br>本地角色 · 双图形接口验证</div></header><nav></nav>
<section><article>
<div id="stage"><img id="live" alt="实机画面"><img hidden id="past" alt="调整前"><b style="left:14px">调整前</b><b style="right:14px">本版</b><i></i><input aria-label="左右拖动查看新旧差异" type="range" min="0" max="100" value="50"></div>
<div class="tools"><button id="prev" aria-label="上一张">←</button><button id="next" aria-label="下一张">→</button><span class="tiny" id="n"></span><button id="compare">前后对照</button><button id="api">DX11</button><a id="orig" target="_blank">2K 原图 ↗</a></div>
<h2></h2><p id="note"></p><svg style="display:none" id="map" role="img" aria-label="实跑轨迹与接触测试位置" viewBox="-440 -180 890 505"></svg>
<div id="pininfo" aria-live="polite"></div>
</article><div id="strip"><div class="tiny" id="subtitle"></div><div id="side"></div></div></section>
<footer><span class="tiny">BLENDER 5.2 · UNITY 2022.3</span><a href="DX11-vision-routes.csv">实跑统计</a><a href="DX11-skin.csv">面部亮度</a><a href="DX11-Vision/push.csv">逐处碰撞</a><a href="Timings.csv">帧时间</a><a href="Verified.json">核验记录</a></footer></main>
<script>
const groups=__GROUPS__, traces=__TRACES__, trees=__TREES__, $=s=>document.querySelector(s)
let page=0, row=0, dual=false, mix=false
const button=(node,t,action)=>{let b=document.createElement('button');b.textContent=t;b.onclick=action;$(node).append(b);return b}
function clip(){let v=$('input').value;$('#past').style.clipPath='inset(0 '+(100-v)+'% 0 0)';$('i').style.left=v+'%'}
$('input').oninput=clip
function pathDraw(pos,tree){
 let map=$('#map'),info=$('#pininfo'),pick=tree>=0
 map.style.display=pos||pick?'block':'none';info.textContent=''
 map.classList.toggle('picker',pick)
 map.setAttribute('viewBox',pick?'-520 -236 1090 620':'-440 -180 890 505')
 map.onpointerdown=map.onpointermove=null
 if(!pos&&!pick)return
 if(pick){
   let layers=Object.values(traces).map(pts=>'<polyline stroke="#355457" stroke-width="5" fill="none" points="'+pts.map(q=>q[0]+','+(-q[1])).join(' ')+'"/>').join('')
   map.innerHTML=layers+trees.map(([x,y,id])=>'<circle cx="'+x+'" cy="'+(-y)+'" fill="'+(id==tree?'#ffa362':'#ade988')+'" r="'+(id==tree?10:4.5)+'"/>').join('')+'<circle id="cursor" stroke="#fff" stroke-width="2.8" fill="none" r="14"/>'
   const draw=([x,y,id,run,d,stops])=>{
     $('#cursor').setAttribute('cx',x);$('#cursor').setAttribute('cy',-y)
     info.textContent='图中橙点为照片位置。移动指针查看其他树干的实测值。  #'+id+'  ·  '+stops+' / 4 方向挡停  ·  推进 '+run+' 米  ·  漂移 '+d+' 米'
   }
   draw(trees[tree])
   map.onpointerdown=map.onpointermove=e=>{
     const p=new DOMPoint(e.clientX,e.clientY).matrixTransform(map.getScreenCTM().inverse())
     const dist=([x,y])=>Math.hypot(x-p.x,y+p.y)
     draw(trees.reduce((a,b)=>dist(a)<dist(b)?a:b))
   }
   return
 }
 map.innerHTML=Object.entries(traces).map(([k,line])=>'<polyline fill="none" stroke="'+(k===pos[2]?'#c8fa95':'#476065')+'" stroke-width="6" points="'+line.map(q=>q[0]+','+(-q[1])).join(' ')+'"/>').join('')+'<circle r="15" fill="#ec9c55" stroke="#fff" stroke-width="4" cx="'+pos[0]+'" cy="'+(-pos[1])+'"/>'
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
document.onkeydown=e=>{if(e.target!==$('input')&&['ArrowLeft','ArrowRight'].includes(e.key)){e.preventDefault();choose(row+(e.key==='ArrowRight'?1:-1))}}
let [g=0,r=0,d=0,m=0]=location.hash.slice(1).split('-').map(Number);dual=!!d;mix=!!m;change(groups[g]?g:0,Number.isFinite(r)?r:0)
</script></html>"""
def dump(v):return json.dumps(v,ensure_ascii=False,separators=(',',':'))
page=page.replace('__METRICS__',f"{s['runs']} 条路线 &nbsp; / &nbsp; {s['distance']/1000:.2f} 公里 &nbsp; / &nbsp; {s['presses']} 处顶撞").replace('__GROUPS__',dump(groups)).replace('__TRACES__',dump(traces)).replace('__TREES__',dump(trees))
(qa/'阪神全场巡览.html').write_text(page,encoding='utf8')
print([(key,len(val)) for key,val in groups])
