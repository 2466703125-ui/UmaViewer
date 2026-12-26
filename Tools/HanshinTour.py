"""Offline single-page review of unretouched local Unity frames and survey paths."""
from pathlib import Path
import sys,json,csv,shutil
qa,player=map(Path,sys.argv[1:3])
dst=qa/'Tour'
dst.mkdir(exist_ok=True)
for src in (player/'Views/Field').glob('*.png'):
    shutil.copyfile(src,dst/src.name)
for src in (qa/'Atlas-first/FieldBefore').glob('*.png'):
    shutil.copyfile(src,dst/('previous-'+src.name))
paths={k:[] for k in ['inner','outer','dirt']}
for row in csv.DictReader(open(qa/'Alignment.csv')):
    paths[row['line']].append([float(row[k]) for k in ['s_proxy_m','x','height','z']]+[row['curvature_radius_24m']])
frames=[
 ['02-approach','看台背面与场区'],['01-overview','赛道总图'],['06-turf','终点直道'],['07-seats','看台席位'],
 ['08-passage','仁川地下道'],['09-nigawa','架空连廊'],['10-main','二层正门'],['03-ring','遛马场与看台'],
 ['04-rail','围栏与显示屏'],['12-upper','二层休息区'],['05-under','一层中央通道'],['11-balcony','三层门厅'],
 ['13-garden','庭院与花坛'],['17-sunset','黄昏'],['14-rain','夜雨正门'],['15-rain-hall','夜雨地下道'],['16-snow','雪中遛马场']]
for stem,label in frames:assert (dst/(stem+'.png')).exists()
# Preserve the two separate controller generations. Both export the same
# labels and inputs in ground coordinates. These are measured endpoints.
steps=[]
def replay(src):
    with src.open(encoding='utf-8-sig') as f:
        return {(v['name'],float(v['scale']),float(v['stride'])):v for v in csv.DictReader(f)}
before=qa/'StepReplay.csv'
after=player/'Views/Architecture/after-local-steps.csv'
if before.exists() and after.exists():
    old,now=replay(before),replay(after)
    assert len(old)==105 and old.keys()==now.keys()
    for key,a in old.items():
        b=now[key]
        assert all(a[k]==b[k] for k in ('target','sx','sy','sz'))
        def record(v):
            return [float(v[k]) for k in ('travel','offaxis','ey','frontStep')]+[v['halt']=='True']
        steps.append([*key,float(a['target']),record(a),record(b)])
html="""<!doctype html><html lang="zh-CN"><head><meta charset="utf-8"><title>阪神競馬場 · 仁川至看台</title>
<meta name="viewport" content="width=device-width,initial-scale=1">
<style>
*{box-sizing:border-box} body{margin:0;background:#f1efe7;color:#1d382f;font:16px/1.65 'Microsoft YaHei UI',sans-serif} main{max-width:1310px;padding:22px 4vw;margin:auto}
header{display:flex;align-items:center;gap:2em;justify-content:space-between;border-top:4px solid #255a49}
h1{font:600 clamp(26px,3.4vw,47px)/1.32 'Yu Mincho','SimSun',serif;margin:18px 0 7px;letter-spacing:.04em}h2{font-weight:500;margin:26px 0 6px}p{margin:5px 0 15px}small,figcaption{font-size:14px;color:#486358}
button,select{color:inherit;cursor:pointer;font:inherit;background:none;border:1px solid #b6c7b8;border-radius:5px;padding:5px 11px}
button[aria-current=true],button:hover{background:#174d3e;color:white;border-color:#174d3e}nav{display:flex;gap:6px;flex-wrap:wrap;margin:12px 0}nav button{font-size:14px;padding:4px 10px}
a{color:#326658;text-underline-offset:4px}figure{margin:0}
#stage{position:relative;aspect-ratio:16/9;overflow:hidden;background:#234c40}
img{position:absolute;width:100%;height:100%;inset:0}#line{position:absolute;width:2px;top:0;bottom:0;background:#fffffa;box-shadow:0 0 3px #112f2b}
figcaption,#compare,.legend{display:flex;gap:14px;align-items:center;justify-content:space-between;flex-wrap:wrap;padding:7px 0}
#compare{flex-wrap:nowrap;white-space:nowrap}#compare[hidden],#line[hidden],img[hidden]{display:none}input{flex:1;min-width:0;accent-color:#21634d}
section{border-top:1px solid #a6bdae;margin-top:24px;padding-top:10px}
.grid{display:grid;grid-template-columns:1.18fr 1fr;align-items:center;gap:22px}svg{width:100%;display:block;height:auto}
#track{background:#e6ebde;border-radius:14px}#grade{background:#fffdf5;border-bottom:1px solid #90a693;border-radius:8px}output{font-variant-numeric:tabular-nums;font-size:15px}
.eyebrow{letter-spacing:.1em;font-size:12px;color:#466956;text-align:right}strong{color:#174d3e}footer{border-top:1px solid #b7c1b4;margin-top:26px;padding:20px 0;font-size:13px;line-height:2;color:#50655b}
@media(max-width:800px){.grid{grid-template-columns:1fr}.eyebrow{display:none}main{padding:13px}nav button{font-size:12px}header{gap:4px}h1{letter-spacing:0}}
.dist{display:flex;gap:16px;align-items:center;margin:15px 0;flex-wrap:wrap}
.dist>span{width:6em}.dist>div{flex:1;min-width:116px;height:14px;background:#dddcd3;border-radius:3px}
.dist i{display:block;height:100%;border-radius:3px;background:#a76436}#disB{background:#21664c}
.dist output{min-width:220px;text-align:right}.dist+div{margin-bottom:16px}#reading{color:#1d543e}
@media(max-width:615px){.dist output{flex:1 0 100%}.dist{gap:4px}.legend label{display:flex;justify-content:space-between;align-items:center;width:100%}}
</style></head><body><main>
<header><h1>阪神競馬場　仁川至看台</h1><div class="eyebrow">HANSHIN　／　10009<br>BLENDER 5.2　+　UNITY 2022.3</div></header>
<p>选择实机机位。可对照的画面下方有滑块，左右方向键可切换机位。</p>
<figure><div id="stage"><img id="new" alt="本轮 Unity 画面"><img id="old" alt="启用新扩建前" hidden><div id="line" hidden></div></div>
<div id="compare"><span>扩建前</span><input type="range" min="0" max="100" step=".1" value="0" aria-label="扩建前显示比例"><span>当前</span></div>
<figcaption><strong id="label"></strong><span>DX11　·　1440 × 810　·　实机原图　<a id="raw" target="_blank">查看原图</a></span></figcaption></figure>
<nav id="views" aria-label="机位"></nav>
<section><h2>从直道到弯道</h2>
<p>拖动采样位置，同时观察平面位置、局部高程和曲率半径。左图按 Unity 场景轴展示。</p>
<div class="grid"><svg id="track" viewBox="-495 -285 1050 599" role="img" aria-label="草地内外圈和砂地采样路径">
<g transform="translate(0,20)"><path d="M-427 236h100" stroke="#52695d" stroke-width="4"/><text x="-427" y="222" font-size="22" fill="#52695d">100 m</text></g></svg>
<div><div class="legend"><select aria-label="测线" id="course"><option value="inner">草地内圈</option><option value="outer">草地外圈</option><option value="dirt">砂地</option></select><output id="total"></output></div>
<svg id="grade" viewBox="0 0 540 163" role="img" aria-label="采样高程变化"><path d="M12 44H528M12 94H528M12 144H528" stroke="#ccd7c8" fill="none"/></svg>
<div class="legend"><input type="range" min="0" value="0" id="offset" aria-label="沿线采样位置"></div><output id="info"></output></div></div>
<small>测线沿现有模型边缘偏移 5 米，每 2 米取样，采用 24 米弦长邻域估算转弯。高程相对模型零点。里程零点是终点附近的投影点，曲线不能用作正式比赛计距线。<a href="Alignment.csv">原始测量表</a>　<a href="https://www.jra.go.jp/facilities/race/hanshin/course/index.html">JRA 场地数据</a></small></section>
<section id="replay" hidden><h2>在转角处，脚会不会卡住</h2>
<p>遛马场弧形台阶的四个方向共 84 组测试。对照两次实机记录，沿原方向到达的样本从 36 组增至 84 组。另有 21 组专门测试看台斜面前的阻挡。</p>
<div class="legend"><label>位置　<select id="where"><option value="gate-up">遛马场斜向上行</option><option value="gate-down">遛马场斜向下行</option><option value="gate-cross">横过转角</option><option value="gate-reverse">反向过转角</option><option value="seat-rake">看台斜面</option></select></label>
<label>体型比例　<select id="scale"></select></label><label>单次请求位移　<select id="advance"></select></label></div>
<div class="dist"><span>斜向修正前</span><div><i id="disA"></i></div><output id="valA"></output></div>
<div class="dist"><span>当前版本</span><div><i id="disB"></i></div><output id="valB"></output></div>
<p id="reading" aria-live="polite"></p>
<small>条形显示在期望方向上的实际前进距离。偏移指垂直于行走方向的横向距离。到达判定的纵横误差均小于 3 毫米。单次请求位移包括 3 米的压力测试，控制器会自动拆步。<a href="StepReplay.csv">修正前读数</a>　<a href="StepResolved.csv">修正后读数</a></small></section>
<section><h2>亲自走一遍</h2>
<p>开「启动阪神仁川.cmd」，在「自由探索」里点击「仁川地下道」。沿指示牌上楼，穿过连廊和正门，进入遛马场二层。两端楼梯都可下至一楼，沿中央通道穿到赛道一侧。三层入口在餐饮柜台旁。</p>
<p>V 切换第三人称，WASD 移动，B 循环八个落点，Shift 切换速度，R 切赛跑，空格跳跃。0 切天气，F1 或 F10 打开时段和画质，C 环视，Alt 或 Esc 释放鼠标。</p>
<small>本轮以 2025 年重开后公开动线为准。楼梯和屋盖尺寸、室内陈设、站侧转折为推定，城市仅供远观。地图与建筑尚未达到工程测绘精度。<a href="Blender-Layout.png">Blender 比例总图</a>　<a href="HANSHIN_NIGAWA_20261226.md">技术记录</a></small></section>
<footer>© <a href="https://www.openstreetmap.org/copyright">OpenStreetMap contributors</a>　ODbL 1.0　／　<a href="https://maps.gsi.go.jp/development/demtile.html">国土地理院 標高タイル</a>を加工して作成。实机截图只用于本机工程评审。</footer></main>
<script>
const frames=FRAMES, paths=PATHS, $=s=>document.querySelector(s), color={inner:'#397d43',outer:'#104e4a',dirt:'#ac6933'}, ranges={inner:1687.935,outer:2082.188,dirt:1518.535};
let index=0;
const compare=$('#compare input');
function slide(){const v=+compare.value;$('#old').style.clipPath='inset(0 '+(100-v)+'% 0 0)';$('#line').hidden=(v==0||v==100);$('#line').style.left=v+'%'}
function show(i){index=(i+frames.length)%frames.length;let [file,name]=frames[index],can=parseInt(file)<=7;
$('#new').src=$('#raw').href='Tour/'+file+'.png';$('#old').hidden=$('#compare').hidden=!can;if(can)$('#old').src='Tour/previous-'+file+'.png';
compare.value=0;slide();$('#label').textContent=(index+1)+' / '+frames.length+'　　 '+name;[...$('#views').children].forEach((e,j)=>e.setAttribute('aria-current',j==index))}
frames.forEach(([file,n],i)=>{let b=document.createElement('button');b.type='button';b.textContent=n;b.onclick=()=>show(i);$('#views').appendChild(b)});
compare.oninput=slide;show(0);document.addEventListener('keydown',e=>{if(e.target.matches('input,select'))return;if(e.key=='ArrowRight')show(index+1);if(e.key=='ArrowLeft')show(index-1)});
function svg(id,type,attr){let el=document.createElementNS('http://www.w3.org/2000/svg',type);Object.entries(attr).forEach(([k,v])=>el.setAttribute(k,v));$(id).append(el);return el}
const lines={},dot=()=>({r:9,fill:'#db6940',stroke:'white','stroke-width':3});
for(let k in paths){lines[k]=svg('#track','polyline',{fill:'none',stroke:color[k],points:paths[k].map(p=>p[1]+','+p[3]).join(' ')})}
const point=svg('#track','circle',dot()),grade=svg('#grade','polyline',{fill:'none','stroke-width':2.6}),needle=svg('#grade','path',{stroke:'#ae5f2e','stroke-width':1.4}),mark=svg('#grade','circle',{...dot(),r:5});
const x=(j,k)=>12+516*j/(paths[k].length-1),y=p=>44-p[2]*50;
function position(){let k=$('#course').value,j=+$('#offset').value,p=paths[k][j];
point.setAttribute('cx',p[1]);point.setAttribute('cy',p[3]);mark.setAttribute('cx',x(j,k));mark.setAttribute('cy',y(p));needle.setAttribute('d','M'+x(j,k)+' 4V159');
$('#info').textContent=p[0]+' m　 高程 '+p[2].toFixed(2)+' m　 '+(p[4]?'局部半径约 '+p[4]+' m':'近似直线或大半径')}
function track(){let k=$('#course').value;$('#total').textContent='测线长 '+ranges[k].toFixed(1)+' m';$('#offset').max=paths[k].length-1;$('#offset').value=0;
for(let j in paths){lines[j].setAttribute('stroke-width',j==k?7:4);lines[j].setAttribute('opacity',j==k?1:.25)}
grade.setAttribute('points',paths[k].map((p,j)=>x(j,k)+','+y(p)).join(' '));grade.setAttribute('stroke',color[k]);position()}
$('#course').onchange=track;$('#offset').oninput=position;track();const tests=REPLAYS;
if(tests.length){
  const select=(id,col,def,suffix)=>{const el=$(id);
    for(const value of [...new Set(tests.map(t=>t[col]))].sort((a,b)=>a-b))el.add(new Option(value+suffix,value));
    el.value=def;
  };
  select('#scale',1,1,'');select('#advance',2,.061,' m');
  function readings(){
    const row=tests.find(t=>t[0]===$('#where').value&&t[1]===+$('#scale').value&&t[2]===+$('#advance').value);
    const [location,,,target,a,b]=row;
    const showBar=(id,v)=>{
      $('#dis'+id).style.width=Math.max(0,Math.min(100,v[0]*100/target))+'%';
      $('#val'+id).textContent=v[0].toFixed(3)+' m　横偏 '+Math.abs(v[1]).toFixed(3)+' m';
    };
    showBar('A',a);showBar('B',b);
    $('#reading').textContent='目标 '+target.toFixed(1)+' 米。'+(location==='seat-rake'?'前方支撑面高出 '+(b[3]*100).toFixed(1)+' 厘米，超过 24 厘米单步上限，角色停住。':(a[4]?'此前在转角停住。':Math.abs(a[1])>=.003?'此前滑向侧边。':'此前也可直达。')+'当前抵达，脚底高程 '+b[2].toFixed(3)+' 米。');
  }
  for(const sel of document.querySelectorAll('#replay select'))sel.onchange=readings;
  readings();$('#replay').hidden=false;
}
document.documentElement.dataset.ready='true';
</script></body></html>"""
(qa/'阪神实机导览.html').write_text(html.replace('REPLAYS',json.dumps(steps)).replace('FRAMES',json.dumps(frames,ensure_ascii=False)).replace('PATHS',json.dumps(paths)),encoding='utf8')
