"""Build the two-venue offline review from a matched pair of LinkChecks runs.
Usage: python Tools/InfieldReview.py QA_ROOT 4
"""
from pathlib import Path
from itertools import groupby
import csv, sys, json, struct, re, math

qa=Path(sys.argv[1])
version=sys.argv[2]
venues=[
    ('T','东京','10006',[
        ('dirt','砂地东西口','砂地西口','沿绿篱之间的红色坡道下行。直行可从另一侧出地面。','view-dirt spot-27 spot-28'),
        ('paddock','地下马道支线','砂地东口','在砂地马道中段转弯，经支线接上通向本马场和亮相圈的既有马道。','view-fork'),
        ('garden-crossing','内场东西连廊','内场西廊','从绿顶雨棚进入，沿黄色导向砖行进。岔口直行可到东侧，右转可去南口。','view-canopy spot-29 spot-30'),
        ('south','内场南口','内场南口','顺坡进入南段，在岔口朝西口方向走，回到内场雨棚。','spot-33'),
        ('east-return','东侧马道','东侧马道','经过两座入口之间的短弯道，沿另一侧上坡。','spot-34'),
        ('rose-stairs','花园短梯','花园台阶','九级踏步直达上层广场，梯侧保留花池，梯口有防滑条。','view-steps spot-31'),
        ('rose-ramp','花园缓坡','花园缓坡','从花架下层转入平台，沿挡墙上行，在顶部转向广场。','view-ramp view-landing spot-32'),
        ('rose-garden','花架下穿行','花园台阶','沿下层小路从花架下方横穿，经过缓坡下端。','view-rose')]),
    ('H','阪神','10009',[
        ('inner','内场两口','内场马道','内场东西两条坡道相连，中央岔口通向直道侧。','view-inner spot-24'),
        ('outer','直道两口','直道马道','沿直道侧下行，穿过丁字口，沿对侧缓坡出地面。','spot-25'),
        ('crossing','直道下穿','内场马道','从内场东侧转入地下连线，出直道西侧。',''),
        ('public','看台弯坡','内场连廊','沿黄色导向带转弯，经看台侧的弧形坡道回到地面。','view-public view-stand spot-26 spot-27'),
        ('backstretch','后直道深槽段','后直马道','从后直道西侧下行，经过既有深槽下方的地下段。','view-under spot-28'),
        ('back-spur','低门洞支线','内场岔口','从低门洞进入后直道支线，穿过交汇处，沿另一端上坡。','spot-29')])
]
data=[]
frames=meters=contacts=0
for prefix,name,code,groups in venues:
    folder=qa/(prefix+version)
    report=(qa/(folder.name+'-11.log')).read_text(encoding='utf-8',errors='replace')
    assert re.search(r'\[InfieldQA\] Finish \w+ faults=0',report)
    with (folder/'contact.csv').open() as fp:
        hits=list(csv.DictReader(fp))
    assert all(int(row['invalid'])==0 and abs(float(row['gapError']))<.045 for row in hits)
    contacts+=len(hits)
    with (folder/'travel.csv').open() as fp:
        runs={k:list(g) for k,g in groupby(csv.DictReader(fp),lambda row:row['run'])}
    for key,label,spot,note,extras in groups:
        out,back=runs[key+'-out'],runs[key+'-back']
        assert all(int(row['mask'])==0 for row in out+back)
        steps=len(out)+len(back)
        length=sum(float(row['step']) for row in out+back)
        frames+=steps;meters+=length
        x=0;line=[];route=[]
        for row in out:
            x+=float(row['step'])
            line.append((x,float(row['y']),row['covered']=='True'))
            route.append((float(row['x']),float(row['z'])))
        def reduce(points):
            out=points[::max(1,len(points)//280)]
            if out[-1]!=points[-1]:out.append(points[-1])
            return [[round(x,3),round(y,3),*rest] for x,y,*rest in out]
        extra=[folder/(s+'.png') for s in extras.split()]
        images=extra+sorted(folder.glob(key+'-out-*.png'))+sorted(folder.glob(key+'-back-*.png'))
        assert len(images)>len(extra)
        for file in images:
            with file.open('rb') as fp:assert struct.unpack('>II',fp.read(24)[16:24])==(2560,1440)
        data.append(dict(course=name,code=code,key=key,title=label,spot=spot,note=note,
                         length=round(length,1),frames=steps,lo=round(min(p[1] for p in line),2),
                         hi=round(max(p[1] for p in line),2),grade=reduce(line),path=reduce(route),
                         photos=[f.relative_to(qa).as_posix() for f in images]))
print('INFIELD',len(data),sum(len(x['photos']) for x in data),frames,round(meters,2),contacts)
html=r"""<!doctype html>
<html lang="zh-Hans"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>地下与花园 · 东京和阪神</title>
<style>
*{box-sizing:border-box}
body{margin:0;background:#f4f2ea;color:#193b35;font:15px/1.6 "Microsoft YaHei UI",sans-serif}
main,header{width:min(1510px,94vw);margin:auto}
header{display:flex;align-items:center;justify-content:space-between;padding:29px 0 23px;gap:18px;flex-wrap:wrap}
em,small{color:#537468;letter-spacing:.09em;font-style:normal;font-size:12px}
h1{font:700 32px/1.25 "Microsoft YaHei UI",sans-serif;letter-spacing:.04em;margin:5px 0 0}
nav{display:flex;gap:4px;background:#e3e7dd;padding:4px;border-radius:7px}
button,a{font:inherit;color:inherit;cursor:pointer;text-decoration:none}
button{border:0;background:none;padding:8px 16px;border-radius:4px}
button:hover,a:hover{background:#d9e2d8}
button.on,.on:hover{background:#164d40;color:#fff}
main{display:grid;grid-template-columns:225px minmax(0,1fr);gap:26px}
aside{border-top:1px solid #9cb0a3}
aside button{display:flex;gap:16px;align-items:center;width:100%;padding:12px 14px;text-align:left;border-bottom:1px solid #d4dacf}
aside button span{font:12px Consolas;opacity:.69}
figure{margin:0;position:relative}
figure img{display:block;width:100%;aspect-ratio:16/9;background:#17392f;object-fit:contain;border-radius:7px}
figure a{display:block}
figcaption{display:flex;gap:11px;align-items:center;position:absolute;bottom:16px;right:16px;background:#10382fe0;color:white;border-radius:5px;font-size:13px}
figcaption button{font-size:21px;line-height:1}
figcaption button:hover{background:#FFFFFF36}
#strip{display:flex;gap:6px;margin:9px 0 19px;overflow-x:auto;scrollbar-width:thin;padding-bottom:4px}
#strip button{flex:none;padding:2px;border:2px solid transparent;border-radius:4px}
#strip button.on{background:none;border-color:#2b755a}
#strip img{width:104px;display:block;aspect-ratio:16/9;object-fit:cover;border-radius:2px}
h2{font-size:23px;margin:3px 0 6px}p{margin:4px 0 12px;color:#496359}
.measure{display:grid;grid-template-columns:1fr 2fr;gap:20px}
article{border-top:1px solid #a6b7aa;padding-top:12px}
svg{width:100%;height:104px;display:block}strong{color:#154b39}
details{font-size:13px;color:#506b61;border-top:1px solid #b6c4ba;margin:18px 0 45px;padding:15px 0}
summary{cursor:pointer}details a{text-decoration:underline}
@media(max-width:860px){main{display:block}aside{display:flex;overflow-x:auto;margin-bottom:14px}aside button{min-width:max-content;gap:8px;font-size:14px;padding:7px}header{padding:15px 0}.measure{grid-template-columns:1fr}h1{font-size:24px}}
</style>
<header><div><em>UMA VIEWER　 /　 2560 × 1440</em><h1>内场通道与花园</h1></div>
<nav><button id="T" onclick="openGroup(0)">东京　10006</button><button id="H" onclick="openGroup(8)">阪神　10009</button></nav></header>
<main><aside id="rail"></aside>
<section><figure><a id="link" target="_blank"><img id="photo" alt="角色实跑与入口检查"></a>
<figcaption><button onclick="slide(-1)" aria-label="上一张">‹</button><span id="count"></span><button onclick="slide(1)" aria-label="下一张">›</button></figcaption></figure>
<div id="strip"></div>
<small id="hint"></small><h2 id="title"></h2><p id="note"></p>
<div class="measure"><article><strong>平面轨迹</strong>　<small>圆点标示出发处</small><svg id="plan" viewBox="0 0 270 100"></svg></article>
<article><strong id="numbers"></strong><svg id="elev" viewBox="0 0 590 100"></svg><small id="level"></small></article></div>
<details><summary>查看实跑方法和原始记录</summary>
<p>在整合版选择对应赛场，按 V 自由探索，翻页后点击标出的地点。上图点击可查看原始 PNG，左右方向键切换。地点按钮便于抵达附近区域，实跑起点以图中圆点为准。</p>
<p>两场共 14 条路线。晴天去程和雨天回程均由本地角色控制器逐步移动，未在途中传送。轨迹和高程展示去程，纵轴独立缩放，距离为往返水平行程，路线之间有重叠。蓝色线段记录角色头部的遮蔽判断。地下走线、装饰和指示牌为场景设计推定。</p>
<div id="files"></div></details></section></main>
<script>
const data=DATA, $=id=>document.getElementById(id)
let current=0,index=0
function slide(offset){
 const d=data[current],arr=d.photos;index=(index+offset+arr.length)%arr.length
 $('link').href=$('photo').src=arr[index]
 $('photo').alt=d.course+' '+d.title+' '+(index+1)
 $('count').textContent=(index+1)+' / '+arr.length
 Array.from($('strip').children).forEach((b,k)=>b.classList.toggle('on',k===index))
 let b=$('strip').children[index];$('strip').scrollLeft=b.offsetLeft-$('strip').offsetLeft-25
}
function line(q,c){return '<polyline fill="none" stroke="'+c+'" stroke-width="2.7" stroke-linejoin="round" stroke-linecap="round" points="'+q.map(t=>t.join(',')).join(' ')+'"/>'}
function openGroup(i){
 current=i;index=0;const d=data[i]
 $('T').className=i<8?'on':'';$('H').className=i>=8?'on':''
 $('rail').innerHTML=data.map((x,k)=>x.code===d.code?'<button class="'+(i===k?'on':'')+'" onclick="openGroup('+k+')"><span>'+String(k%8+1).padStart(2,'0')+'</span>'+x.title+'</button>':'').join('')
 $('title').textContent=d.course+'　'+d.title
 $('hint').textContent='自由探索　/　'+d.spot+'　·　点击大图查看原片'
 $('note').textContent=d.note
 $('numbers').textContent='往返 '+d.length+' 米　·　'+d.frames.toLocaleString()+' 次移动采样'
 $('level').textContent='场地局部高程 '+d.lo+' 至 '+d.hi+' 米　 /　蓝线为遮蔽段'
 $('strip').innerHTML=d.photos.map((x,k)=>'<button onclick="index='+k+';slide(0)"><img loading="lazy" alt="'+(k+1)+'" src="'+x+'"></button>').join('')
 let xx=d.path.map(x=>x[0]),yy=d.path.map(x=>x[1]),x0=Math.min(...xx),y0=Math.min(...yy),w=Math.max(...xx)-x0,h=Math.max(...yy)-y0,s=Math.min(235/Math.max(.01,w),80/Math.max(.01,h))
 let plan=d.path.map(([x,y])=>[135+s*(x-x0-w/2),50-s*(y-y0-h/2)])
 $('plan').innerHTML=line(plan,'#217356')+'<circle cx="'+plan[0][0]+'" cy="'+plan[0][1]+'" r="4" fill="#c17735"/>'
 let elev=d.grade.map(([x,y])=>[4+x*580/d.grade.at(-1)[0],87-(y-d.lo)*74/Math.max(.24,d.hi-d.lo)])
 $('elev').innerHTML=line(elev,'#29785a')+elev.slice(1).map((p,k)=>d.grade[k][2]?line([elev[k],p],'#33749d'):'').join('')
 let f=d.photos[0].split('/')[0]
 $('files').innerHTML='<a href="'+f+'/travel.csv">移动记录</a>　<a href="'+f+'/contact.csv">碰撞记录</a>　<a href="'+f+'-11.log">运行日志</a>'
 slide(0)
}
document.addEventListener('keydown',e=>{if(e.key==='ArrowRight')slide(1);if(e.key==='ArrowLeft')slide(-1)})
openGroup(0)
</script></html>"""
(qa/'内场巡览.html').write_text(html.replace('=DATA,','= '+json.dumps(data,ensure_ascii=False,separators=(',',':'))+','),encoding='utf8')
