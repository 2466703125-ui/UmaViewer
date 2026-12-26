"""Build the local inspection tour from actual player captures. Run with the dated evidence folder."""
import csv, json, sys, math
from pathlib import Path
out=Path(sys.argv[1])
def rows(name):
    with (out/name).open(encoding='utf-8-sig') as f:return list(csv.DictReader(f))
def data(name):return {r['id']:r for r in rows(name+'-Clearance/cases.csv')}
a=data('initial')
b=data('qhd')
assert len(a)==13 and len(b)==25
barrier={'422p':'后方建筑紧抵护栏，原地起跳后应落回近侧。','754p':'落点被高树篱占据，护栏后没有足够的站立空间。','755p':'相邻树篱仍挡住落点，沿栏往相反方向能找到空地。','963m':'北侧转角靠近棚屋门口，继续沿栏至第 965 段附近再跳。'}
def shot(group,key):
    path=group+'/'+key+'.png'
    assert (out/path).stat().st_size>1000,path
    return path
courses=[]
def add(t,cards):courses.append([t,cards])
def clear(k):return shot('qhd-Clearance',k)
def before(k):return shot('initial-Clearance',k)
def lvl(k):return shot('qhd-Levels',k)
cards=[]
for name,desc in [
 ('01-media','一层 · 媒体街'),('02-vault','一层 · 柱廊与用餐区'),('03-gate','二层 · 服务厅入口'),('04-service','二层 · 问讯与自助服务'),
 ('05-food','三层 · 餐饮柜台'),('06-street','三层 · 美食街'),('16-return','三层 · 中央连廊'),('07-stair','三层 · 西侧楼梯'),
 ('08-west','四层 · 指定席隔间'),('09-reserved','四层 · 独立座位'),('15-window','四层 · 临场窗边'),
 ('10-gallery','五层 · 长廊'),('11-desks','五层 · 桌席'),('17-seat','五层 · 桌面近景'),
 ('12-group','六层 · 团体室'),('13-lounge','六层 · 休息区'),('14-night','三层 · 雨夜咖啡厅')]:
    cards.append([desc,'当前画面为本机 Unity 采集。楼层功能参照 JRA 公布的场内图，装潢、屏幕内容、开间与楼梯位置均为拟合。',[['实机视角',lvl(name)]]])
add('看台内景',cards)
av=rows('qhd-Levels/avatar.csv')
assert len(av)>0 and av[-1]['leg']=='41' and all(r['supported']=='True' and r['clear']=='True' for r in av)
cards=[]
for i,label in zip([3,5,9,11,13,15,17,19,23,25,27,29,31,33,37,39],['一层上二层','二层上三层','西梯 3F 上行','西梯至 4F','西梯 4F 上行','西梯至 5F','西梯 5F 上行','西梯至 6F','东梯 6F 下行','东梯至 5F','东梯 5F 下行','东梯至 4F','东梯 4F 下行','东梯至 3F','三层下二层','二层下一层']):
    vals=[r for r in av if int(r['leg'])==i]
    cards.append([label,f"连续回路第 {i} 段。脚下标高从 {float(vals[0]['height']):.2f} 米变至 {float(vals[-1]['height']):.2f} 米。回路全长 {float(av[-1]['distance']):.2f} 米，{len(av):,} 次采样。转弯时原地改变朝向。",[['跟随视角',lvl(f'run-{i:02d}')]]+([['修正前的遮挡 · 810p',shot('live-Levels','run-03')]] if i==3 else [])])
add('上下楼实跑',cards)
cards=[]
for k,old in a.items():
    if k=='slope':continue
    r=b[k];hard=k in barrier
    sign='正向' if k.endswith('p') else '反向'
    title=f"{k[:-1]} · {sign}　"+('沿栏改道' if hard else '原点通过')
    text=f"栏杆中心线记为零，负值在起跳侧。原版落点 {float(old['landing']):+.2f} 米，本版 {float(r['landing']):+.2f} 米。"
    photos=[['本版侧视',clear(k+'-side')],['旧版侧视 · 810p',before(k+'-side')],['接近',clear(k+'-entry')],['结束位置',clear(k+'-exit')]]
    if hard:
        alt='detour'+k
        dx=float(b[alt]['x'])-float(r['x']);dz=float(b[alt]['z'])-float(r['z'])
        turn='右' if dx*float(r['dz'])-dz*float(r['dx'])>0 else '左'
        text+=barrier[k]+f"面向跨越方向，沿栏向{turn}约 {math.hypot(dx,dz):.2f} 米，再转向起跳。实测落在栏后 {float(b[alt]['landing']):.2f} 米。"
        photos += [['绕行起跳',clear(alt+'-entry')],['绕行侧视',clear(alt+'-side')],['绕行落点',clear(alt+'-exit')]]
    elif k=='851m':text+='旧版角色在此方向已能通行，原自动探针未通过。这次两种检查均通过。'
    else:text+='实跑先在栏前减速，起跳后检查身体净空、鞋底高度和落脚面。'
    text+=f"　Unity 栏顶坐标 ({float(r['x']):.1f}, {float(r['y']):.1f}, {float(r['z']):.1f})。"
    cards.append([title,text,photos])
add('跨栏 12 向',cards)
tr=rows('qhd-Clearance/frames.csv')
cards=[['原始斜面 · 62','同一段输入下，旧版脚下误碰一块平铺的面，新版沿实际斜坡运动。下方另列四处坡口的双向实跑。',[['本版结束',clear('slope-exit')],['旧版结束 · 810p',before('slope-exit')],['本版侧视',clear('slope-side')],['旧版侧视',before('slope-side')]]]]
for k,u in [('62','62.0'),('116','116.9'),('222','222.0'),('275','275.0')]:
    for suffix,word in [('down','下坡'),('up','上坡')]:
        key='r'+k+suffix
        run=[v for v in tr if v['id']==key]
        assert all(v['clear']=='True' for v in run)
        cards.append([f"U {u} · {word}",f"U 为沿看台的建模坐标，单位为米。{len(run)} 帧记录，脚下标高从 {float(run[0]['y']):.3f} 米变到 {float(run[-1]['y']):.3f} 米。已保留坡底原有的封闭门。",[['行进中',clear(key+'-grade')]]])
add('斜面与坡口',cards)
cards=[]
for name,title in [('food-walk','三层美食街行进'),('sixth-room','六层团体室'),('upper-concourse','上层通道'),('upper-pan','上层转动镜头'),('upper-walk','上层行进'),('turf-follow','草地跟跑'),('turf-orbit','草地环绕'),('gallery','遛马环廊'),('approach','正门引道')]:
    frames=[float(v['ms']) for v in rows('qhd-RealtimePerf/current-2560x1440.csv') if v['samples']=='4' and v['scene']==name]
    assert len(frames)>20
    slow=sorted(frames,reverse=True)[:max(1,len(frames)//100)]
    info=f"2560 × 1440　平均 {1000*len(frames)/sum(frames):.2f} FPS，1% 低帧率 {1000*len(slow)/sum(slow):.2f} FPS，最慢帧 {max(frames):.2f} 毫秒。RTX 5070 Laptop，DX11，4× MSAA，60 帧上限。每段约 4.5 秒，截图取自预热结束时。"
    cards.append([title,info,[['2K 窗口',shot('qhd-RealtimePerf','current-'+name+'-user')],['810p 对照',shot('RealtimePerf','current-'+name+'-user')]]])
add('2K 实测',cards)
# A measured height profile using horizontal travel along the actual run.
# Downsample for the SVG, preserving every turn.
def trace(v):return [round(float(v['distance']),2),round(float(v['height']),3)]
tracks=[]
for leg in range(1,42):
    route=[r for r in av if int(r['leg'])==leg]
    assert route
    tracks.append([leg,[trace(r) for r in route[::5]+[route[-1]]]])
page="""<!doctype html><html lang="zh-Hans"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>阪神竞马场　看台与跨栏实走</title>
<style>
*{box-sizing:border-box}body{background:#101c20;color:#eff1e9;font:16px/1.65 "Microsoft YaHei UI",Arial,sans-serif;margin:0;--muted:#afc4c2;--accent:#afedc5}main{width:min(1500px,95%);margin:0 auto;padding:24px 8px}header,nav,.row,.opts,aside,section{display:flex}header,.row{justify-content:space-between;align-items:center;gap:16px}header{margin-bottom:18px}small,footer{color:var(--muted)}small{letter-spacing:.07em}b{color:var(--accent);font-weight:600}h1{font-size:clamp(24px,2.1vw,36px);line-height:1.4;margin:1px 0 5px;letter-spacing:.04em}header p{font-size:14px;color:#c8d9d3;margin:0}nav,.opts{gap:6px;flex-wrap:wrap}
button{border:0;font:inherit;cursor:pointer;border-radius:5px;padding:8px 15px;color:var(--muted);background:#1d3036;white-space:nowrap}button:hover,button:focus-visible{color:white;background:#30474b}button.active{color:#0b3029;background:var(--accent)}
section{gap:24px;margin-top:22px}aside{gap:3px;flex-direction:column;flex:0 0 246px;max-height:min(820px,76vh);overflow:auto;scrollbar-width:thin;scrollbar-color:#496465 #132327}aside button{background:transparent;text-align:left;font-size:15px;padding:8px 10px}aside span{display:inline-block;width:34px;font:13px Consolas;opacity:.65}
article{flex:1;min-width:0}img{width:100%;display:block;aspect-ratio:16/9;object-fit:contain;background:#081013;border-radius:6px}h2{margin:0;font-size:22px}.row{margin-top:13px}.opts button{font-size:14px;padding:5px 12px}article p{color:#c9d7d4;margin:8px 0;max-width:92ch}footer{padding:17px 0 6px;border-top:1px solid #344447;margin-top:22px;font-size:14px}a{color:var(--accent);text-decoration:underline;text-underline-offset:4px}footer a{margin-right:17px}.tag{color:#dcc386}.row .arrows button{padding:5px 13px}.arrows{display:flex;gap:5px}
@media(max-width:960px){header,section{display:block}nav{margin-top:15px}aside{flex-direction:row;max-width:100%;margin-bottom:12px;padding-bottom:5px}nav button{font-size:14px;padding:7px 10px}h2{font-size:18px}article p{font-size:14px}}
</style>
<main>
<header><div><small>HANSHIN　/　NIGAWA　　<span class="tag">2026.12</span></small><h1>阪神竞马场　看台与跨栏实走</h1><p>2560 × 1440　·　实机记录　 ·　用左右方向键浏览，点击画面查看原图</p></div><nav></nav></header>
<section><aside></aside><article><a id="full" target="_blank" rel="noopener"><img alt="实机画面"></a>
<div class="row"><h2></h2><div class="arrows"><button aria-label="上一处" onclick="shift(-1)">←</button><button aria-label="下一处" onclick="shift(1)">→</button></div></div>
<p id="text"></p><div id="profile"></div><div class="opts"></div></article></section>
<footer><b>实跑记录</b>　　<a href="qhd-Levels/avatar.csv">楼层逐帧轨迹</a><a href="qhd-Levels/stride.csv">体型与步长</a><a href="qhd-Levels/fixtures.csv">室内碰撞</a><a href="qhd-Clearance/cases.csv">25 个案例</a><a href="qhd-Clearance/frames.csv">跨栏逐帧记录</a><a href="venue-Architecture/after-local-steps.csv">斜面与转角</a><a href="HANSHIN_CIRCULATION_20261226.md">建模依据与局限</a></footer></main>
<script>
const data=__DATA__,q=s=>document.querySelector(s)
let [cat,i,j]=[0,4,0]
function group(el,names,idx,click,count=false){
 const host=q(el); host.replaceChildren()
 names.forEach((title,k)=>{
  const b=document.createElement("button")
  if(count){const num=document.createElement("span");num.textContent=String(k+1).padStart(2,"0");b.append(num)}
  b.append(document.createTextNode(title))
  b.className=k===idx?"active":""
  b.onclick=()=>click(k)
  host.append(b)
 })
}
const profile=__GRAPH__
function chart(){
 const host=q("#profile")
 if(cat!==1){host.innerHTML='';return}
 const leg=[3,5,9,11,13,15,17,19,23,25,27,29,31,33,37,39][i],end=profile[40][1].at(-1)[0]
 const X=x=>50+x*(920/end),Y=y=>103-y*3.44
 const refs=[0,5.55,9.26,14.79,20.32,25.85].map((h,i)=>'<path d="M50 '+Y(h)+'H970" stroke="#30484d"/><text x="12" y="'+(Y(h)+4)+'">'+(i+1)+'F</text>').join('')
 const line=profile.map(([n,pts])=>'<polyline points="'+pts.map(([x,y])=>X(x)+','+Y(y)).join(' ')+'" stroke="'+(n==leg?'#f8c477':'#80c8ad')+'" stroke-width="'+(n==leg?6:2.4)+'" stroke-linecap="round" fill="none"/>').join('')
 const point=profile[leg-1][1].at(-1)
 host.innerHTML='<svg viewBox="0 0 1000 138" role="img" aria-label="一至六层实跑高度曲线" fill="#aac5be" font-size="13" style="width:100%;max-height:140px;background:#13262b;border-radius:6px">'+refs+line+'<circle cx="'+X(point[0])+'" cy="'+Y(point[1])+'" r="5" fill="#f8c477"/><text x="50" y="128">0 m</text><text x="500" text-anchor="middle" y="128">累计行程　'+point[0].toFixed(1)+' m　　 当前路段以金色标出</text><text x="970" text-anchor="end" y="128">'+end.toFixed(1)+' m</text></svg>'
}
function show(){
 chart()
 const entries=data[cat][1],item=entries[i]
 group('nav',data.map(d=>d[0]),cat,k=>{cat=k;i=j=0;show()})
 group('aside',entries.map(e=>e[0]),i,k=>{i=k;j=0;show()},true)
 group('.opts',item[2].map(p=>p[0]),j,k=>{j=k;show()})
 const pick=q("aside .active"),list=q("aside")
 if(innerWidth>960)list.scrollTop=pick.offsetTop-list.offsetTop-list.clientHeight/2
 else list.scrollLeft=pick.offsetLeft-list.offsetLeft-list.clientWidth/2
 q('h2').textContent=item[0];q('#text').textContent=item[1];q('img').alt=item[0]
 document.body.dataset.ready='loading';q('img').onload=()=>document.body.dataset.ready='true'
 q('#full').href=q('img').src=item[2][j][1]
 history.replaceState(null,"","#"+[cat,i,j].join('-'))
}
function shift(d){const n=data[cat][1].length;i=(i+n+d)%n;j=0;show()}
document.addEventListener('keydown',e=>{if(e.key==='ArrowRight'||e.key==='ArrowLeft'){e.preventDefault();shift(e.key==='ArrowRight'?1:-1)}})
const [t,r,s]=location.hash.slice(1).split('-').map(Number)
if(data[t]?.[1]?.[r]?.[2]?.[s]){cat=t;i=r;j=s}
show()
</script></html>"""
path=out/'阪神看台与跨栏.html'
path.write_text(page.replace('__GRAPH__',json.dumps(tracks)).replace('__DATA__',json.dumps(courses,ensure_ascii=False)),encoding='utf8')
print(path,[(title,len(lst)) for title,lst in courses])
