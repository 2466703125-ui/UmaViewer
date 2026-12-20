"""Build a local gallery from the Sapporo viewer's fixed-camera captures."""
from argparse import ArgumentParser
from pathlib import Path
import json
import struct
import os

VIEWS = [
    ("cedar", "木亭", "檐口和支撑"),
    ("bench", "长椅", "桌面和金属脚座"),
    ("trees", "林荫", "树冠和草坪"),
    ("track", "内栏", "护栏的接头、螺栓和斜撑"),
    ("soil", "泥地", "沿赛道铺设的耙痕"),
    ("elm", "榆树露台", "绿檐、木梁和台阶"),
    ("dining", "四人桌", "柱脚和桌椅"),
    ("balcony", "花箱", "从赛道一侧回望露台"),
    ("border", "树下花境", "分株、花瓣和叶片"),
    ("home", "主看台", "屋檐、看台和观赛区"),
    ("circuit", "全场", "草地、泥地、内场与周边街区"),
    ("bend", "弯道", "转弯处的草地和护栏"),
    ("back", "对面直道", "赛道外侧林带"),
    ("chute", "引道", "弯道外侧的起跑区域"),
    ("field", "内场", "凉亭群、步道和圆厅"),
    ("deck", "藻岩露台", "木平台、栏杆和花箱（两版均隐藏观众）"),
    ("yard", "外围楼群", "屋面、檐沟和门窗"),
    ("market", "广场", "观景台、场内大屏幕和餐座"),
]

SUMMER_VIEWS = [
    ("finish", "终点直道", "沿直道看草坪、远山和天光"),
    ("grass", "贴地草坪", "近看草叶的层次和受光"),
    ("rail", "内栏", "比较栏杆接头和草地上的投影"),
    ("stand", "主看台", "观察屋檐下的明暗和看台立面"),
    ("flowers", "护栏花带", "沿看台外缘看花箱与护栏"),
    ("grove", "入口树列", "从赛道回望入口树冠和花丛"),
]

VENUE = {
    "MODE": "venue",
    "TITLE": "札幌竞马场 · 全场实机对照",
    "HEADING": "札幌竞马场",
    "NAV": '<nav><button id="tour" onclick="view(9)">全场巡视</button>'
           '<button id="closeup" onclick="view(0)">近景细节</button></nav>',
    "OLD": "精细版",
    "NEW": "全场写实版",
    "FIRST": "1",
    "NOTE": '查看器内按 F8 查看游戏原景，F9 切换精细版与全场写实版，F10 显示或隐藏观众。'
            '建筑与植被参考 <a href="https://www.jra.go.jp/facilities/race/sapporo/rcmap/">JRA 设施资料</a>，'
            '材质使用 <a href="https://polyhaven.com/license">Poly Haven CC0 纹理</a>。周边街区和部分构件为示意设计。',
}

SUMMER = {
    "MODE": "summer",
    "TITLE": "札幌竞马场 · 盛夏直道实机对照",
    "HEADING": "札幌 · 盛夏终点直道",
    "NAV": '<small>晴天　/　六组同机位实机对照</small>',
    "OLD": "全场写实版",
    "NEW": "盛夏高清样板",
    "FIRST": "4",
    "NOTE": "在札幌晴天按 F5 切换全场写实版和盛夏高清样板，按 4 至 9 切换机位。缩放、旋转和全景都保留所选模式。两版截图都隐藏了观众，按 F10 可恢复。",
}

NATURAL = {
    "MODE": "summer natural",
    "TITLE": "札幌竞马场 · 写实材质与光追实机对照",
    "HEADING": "札幌 · 终点直道",
    "NAV": '<nav id="pairs" aria-label="对比组合">'
           '<button onclick="compare(0)">整体对比</button>'
           '<button onclick="compare(1)">仅看材质</button>'
           '<button onclick="compare(2)">仅看光追</button></nav>',
    "OLD": "上一版盛夏",
    "NEW": "写实材质＋光追",
    "FIRST": "4",
    "NOTE": "查看器内按 F3 切换材质，F4 切换光追。开启后可观察全场日照阴影、近处间接光、环境遮蔽和主看台窗中的赛场倒影。",
}

CIRCUIT = {
    **VENUE,
    "MODE": "venue circuit",
    "TITLE": "札幌竞马场 · 写实直道与全场光影实机对照",
    "HEADING": "札幌 · 全场光影",
    "OLD": "上一版 · 直道光追",
    "NEW": "新版 · 全场光影",
    "NOTE": "两版均开启 DX12 光追，使用相同天气、机位和风动相位。切换到「近景细节」查看窗中倒影、阶梯座椅与草叶。",
}

MATERIALS = {
    **VENUE,
    "MODE": "natural circuit materials",
    "TITLE": "札幌竞马场 · 第六阶段材质与光影",
    "HEADING": "札幌 · 材质与光影",
    "NAV": '<nav id="materials"><button id="closeup" onclick="view(0)">版本对照</button>'
           '<button id="tour" onclick="view(9)">材质近景</button></nav>',
    "OLD": "第五阶段", "NEW": "第六阶段",
    "NOTE": "拖动分隔线比较两张实机图。按 ← → 切换，按 1 至 9 选择本组画面。两版使用相同机位、极高画质和 DX12 光追。"
            "近景组可单独查看积水反射，或比较不同天气和时段。",
}

# Each record specifies two captures. The second group compares settings
# within one build, so it carries its own explicit labels.
MATERIAL_PAIRS = [
    ("护栏", "终点直道 · 护栏涂层、金属接头与草叶", "Natural/rail-new"),
    ("草坪", "跑道外侧 · 低角度观察草簇和透光", "Natural/grass-new"),
    ("看台", "正午 · 窗带、钢梁与座椅下方的阴影", "Natural/stand-new"),
    ("入口", "入口广场 · 树池、长椅与铺砖", "Natural/grove-new"),
    ("黄昏", "日落时的终点直道", "Day/finish-clear-dusk"),
    ("背立面", "黄昏 · 檐下与看台背面的窗格", "Day/arcade-clear-dusk"),
    ("雨天", "正午降雨 · 广场倒影与树池", "Day/terrace-rain-noon"),
    ("雨夜", "夜间降雨 · 入口路灯与地面反光", "Day/terrace-rain-night"),
    ("雪地", "积雪 · 围栏下方与草地的交界", "Day/rail-snow-noon"),
    ("积水", "广场 · 固定机位与时钟，单独切换积水反射", "plaza-rain-noon-fallback", "plaza-rain-noon", "近似倒影", "屏幕空间反射"),
    ("夜间积水", "雨夜 · 比较画面内的树木和照明倒影", "plaza-rain-night-fallback", "plaza-rain-night", "近似倒影", "屏幕空间反射"),
    ("玻璃", "看台上层 · 玻璃背后的室内层次", "glass-clear-noon", "glass-clear-dusk", "正午", "黄昏"),
    ("窗面雨痕", "看台上层 · 雨水顺着窗面流下", "glass-clear-noon", "glass-rain-noon", "晴天", "雨天"),
    ("砂地", "内圈直道 · 耙痕与湿砂", "sand-clear-noon", "sand-rain-noon", "晴天", "雨天"),
    ("低角度光", "内圈直道 · 砂土起伏与光照方向", "sand-clear-noon", "sand-clear-dusk", "正午", "黄昏"),
    ("赛道", "终点附近 · 天气对反光的影响", "track-clear-noon", "track-rain-noon", "晴天", "雨天"),
    ("暮色", "终点附近 · 低角度日照与背光", "track-clear-noon", "track-clear-dusk", "正午", "黄昏"),
    ("树影", "广场低机位 · 树影和路灯", "plaza-clear-dusk", "plaza-rain-night", "晴天黄昏", "雨夜"),
]

WEATHER_VIEWS = [
    ("panorama", "看台全景", "从弯道上空看主看台、城市与山脊"),
    ("valley", "远山", "隔着外圈树带看山体和云层"),
    ("avenue", "街区", "从看台后侧看近郊街道和住宅"),
    ("finish", "终点直道", "对比草坪、护栏和终点直道的光照"),
    ("canopy", "顶棚", "从上方看屋盖和旗杆的连接处"),
    ("arcade", "看台背面", "对比入口雨棚、背墙和屋顶"),
    ("annex", "东侧配楼", "观察侧墙、窗带和屋顶"),
    ("terrace", "入口树列", "树冠、铺地和入口花坛"),
    ("rail", "护栏近景", "沿着跑道看草叶和雨雪"),
]

WEATHER = {
    **VENUE,
    "MODE": "weather",
    "TITLE": "札幌竞马场 · 四种天气实机对照",
    "HEADING": "札幌 · 城市与天气",
    "NAV": '<nav id="weather" aria-label="天气">'
           '<button>晴天</button><button>阴天</button><button>雨天</button><button>雪天</button></nav>',
    "OLD": "雪天",
    "NEW": "晴天",
    "NOTE": "独立预览版中按 0 轮换天气，按 Ctrl + Alt + 1 至 9 前往对应机位。远处的楼群和山脊为简化示意。",
}

DAY = {
    **WEATHER,
    "MODE": "weather day",
    "TITLE": "札幌竞马场 · 昼夜与天气实机对照",
    "HEADING": "札幌 · 从清晨到夜晚",
    "NAV": '<nav id="hours" aria-label="时段">'
           '<button>清晨</button><button>正午</button><button>黄昏</button><button>夜晚</button></nav>'
           + WEATHER["NAV"],
    "NOTE": "光追实机截图　·　独立预览版中按 Ctrl + T 自动循环，按 Ctrl + Alt + 1 至 9 切换机位。",
}

HTML = """<!doctype html>
<html lang="zh-CN"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>__TITLE__</title>
<style>
*{box-sizing:border-box}
body{margin:0;background:#0c1719;color:#edf3e8;font:15px "Microsoft YaHei UI",sans-serif}
main{width:min(96vw,max(750px,(100vh - 248px)*1.77778),1810px);margin:auto;padding:17px 0}
header,footer,nav,.row{display:flex;gap:8px;align-items:center;flex-wrap:wrap}
header,footer{justify-content:space-between;gap:12px}
header{margin-bottom:14px}footer{margin:12px 0}
h1{font-size:24px;margin:2px 0;letter-spacing:.05em}
small{letter-spacing:.23em;font:bold 11px Arial;color:#afd1b9}
button{cursor:pointer;color:#d6e5dd;border:none;background:#223335;padding:8px 12px;font:inherit;border-radius:6px}
button:hover{background:#324e4b}button[aria-pressed=true]{background:#bce795;color:#102e25;font-weight:bold}
#tabs button{flex:1;padding:8px 4px;font-size:14px;white-space:nowrap}
#tabs{margin-bottom:11px}
#shot{position:relative;aspect-ratio:16/9;border-radius:10px;overflow:hidden;background:#233333;--cut:34%}
img{display:block;width:100%;position:absolute;inset:0;pointer-events:none}
#old{clip-path:inset(0 calc(100% - var(--cut)) 0 0)}
#handle{position:absolute;top:0;bottom:0;left:var(--cut);width:2px;background:white;box-shadow:0 0 9px #1126}
#handle:after{content:"◀　▶";position:absolute;top:50%;left:50%;transform:translate(-50%,-50%);border-radius:30px;background:#fff;color:#202e2c;padding:8px 10px;white-space:nowrap;font-size:11px}
span{position:absolute;top:13px;left:13px;padding:6px 13px;background:#0a1d20cf;border-radius:6px;font-size:13px}
#right{left:auto;right:13px;background:#bce795;color:#173326}
input{position:absolute;inset:0;height:100%;width:100%;margin:0;opacity:0;touch-action:none;cursor:ew-resize}
#shot:focus-within{outline:2px solid #bce795}
p{color:#a7bfbc;font-size:13px;line-height:1.8;margin:7px 0}
a{color:#bce795}
.summer{background:radial-gradient(ellipse at 80% 0,#143836,transparent 65%),#0b181d;min-height:100vh}
.summer #tabs button:before{content:attr(data-key);margin-right:8px;font:bold 12px Arial;opacity:.72}
.summer header>small{font:13px "Microsoft YaHei UI",sans-serif;letter-spacing:.08em}
.natural{background:radial-gradient(ellipse at top,#2d352e,transparent 74%),#171b18;color:#f5f2e7}
.natural main{padding:12px 0;width:min(96vw,max(680px,(100vh - 228px)*1.77778),1810px)}
.natural small,.natural p{color:#b6bfaf}.natural a{color:#ead4a7}
.natural button{background:#353e36;color:#e1e5da}.natural button:hover{background:#485849}
.natural button[aria-pressed=true],.natural #right{background:#d7dfbd;color:#20291f}
.natural #pairs button[aria-pressed=true]{background:#e9d1a1}
.natural #left{background:#161d18e6}.natural #shot:focus-within{outline-color:#e9d1a1}
.natural #help{display:none}.natural footer{margin:9px 0}
.materials #tabs button{font-size:13px}
#sources{display:flex;gap:14px;font-size:13px}
.weather{background:linear-gradient(150deg,#182839,#0a141d 70%);min-height:100vh;color:#f1f6fa}
.weather button{background:#263c50;color:#e6f0fa}.weather button:hover{background:#35536a}
.weather button[aria-pressed=true],.weather #right{background:#abe6ff;color:#10273a}
.weather #weather button{min-width:70px}.weather a,.weather small{color:#a9d8ef}.weather p{color:#b2c6d1}
.weather #singleLeft,.weather #singleRight{display:none}
.day{background:radial-gradient(ellipse at 20% 0,#242d42,transparent 67%),#0b1220}
.day #hours{border:1px solid #846952;padding:4px;gap:3px;border-radius:9px}
.day #hours button{min-width:66px;background:transparent;color:#f9dbbb}
.day #hours button:hover{background:#504039}
.day #hours button[aria-pressed=true],.day #right{background:#ffd29c;color:#412407}
.day #tabs button{font-size:13px}
@media(max-width:990px){.day header>div{width:100%}.day nav#hours,.day nav#weather{flex:auto}.day header button{flex:1}}
@media(max-width:720px){body{font-size:13px}h1{font-size:21px}#tabs button{flex-basis:18%;font-size:13px}button{padding:6px 8px}}
@media(max-width:720px){.summer #tabs button{flex-basis:30%}.summer footer nav{width:100%}.summer footer button{flex:1}
 .summer header>small{display:none}span{font-size:11px;top:6px;left:6px;padding:4px 6px}#right{right:6px}}
@media(max-width:720px){#pairs{width:100%}#pairs button{flex:1}.natural footer button{padding:7px 2px;font-size:12px}
 .natural header,.natural footer{gap:9px}.natural #caption{font-size:12px}.natural main{width:94vw}}
</style>
<body class="__MODE__">
<main>
<header><div><small>SAPPORO &nbsp; / &nbsp; 10001</small><h1>__HEADING__</h1></div>
__NAV__</header>
<nav id="tabs" aria-label="选择机位"></nav>
<div id="shot"><img id="fresh" alt="__NEW__"><img id="old" alt="__OLD__">
<span id="left">__OLD__</span><span id="right">__NEW__</span><div id="handle"></div>
<input id="split" type="range" min="0" max="100" value="34" step=".1" aria-label="左右拖动比较同一机位"></div>
<footer><strong id="caption" aria-live="polite"></strong>
<nav><button id="singleLeft" onclick="cut(100)">__OLD__</button><button onclick="cut(50)">对半看</button><button id="singleRight" onclick="cut(0)">__NEW__</button></nav>
__LINKS__</footer>
<p id="help">左右拖动分隔线比较两版。按方向键 ← → 切换机位，或按 __FIRST__ 至 9 直接选择。<a id="original" target="_blank" rel="noopener">查看__NEW__原图</a></p>
<p>__NOTE__</p>
</main>
<script>
const shots=__SHOTS__, $=id=>document.getElementById(id), range=$('split')
const firstKey=__FIRST__, groupSize=10-firstKey, grouped=shots.length>groupSize
let active=0, pairing=0
const weather=$('weather'), hours=$('hours')
let hour=2
function reference(){return hour===1?2:1}
function daylight(i){
 hour=i
 Array.from(hours.children).forEach((b,j)=>b.setAttribute('aria-pressed',j===i))
 forecast(pairing)
}
function forecast(i){
 pairing=i
 const buttons=weather.children
 for(let b=0;b<4;b++) buttons[b].setAttribute('aria-pressed',b===i)
 $('old').alt=$('left').textContent=hours?hours.children[reference()].textContent:buttons[i?0:3].textContent
 $('fresh').alt=$('right').textContent=hours?hours.children[hour].textContent:buttons[i].textContent
 view(active)
 cut(0)
}
function compare(index){
 pairing=index
 for(let j=0;j<3;j++) $('pairs').children[j].setAttribute('aria-pressed',index===j)
 const left=index===2?'写实材质 · 光追关':'__OLD__'
 const right=index===1?'写实材质 · 光追关':index===2?'写实材质 · 光追开':'__NEW__'
 $('old').alt=$('left').textContent=$('singleLeft').textContent=left
 $('fresh').alt=$('right').textContent=$('singleRight').textContent=right
 view(active)
}
function cut(v){
 range.value=v
 $('shot').style.setProperty('--cut',v+'%')
 $('handle').hidden=v==0||v==100
 const limit=range.offsetWidth<500?32:16
 $('left').hidden=v<limit
 $('right').hidden=v>100-limit
 if(weather) $('half').textContent=v>0?'查看整幅':'与'+$('left').textContent+'对比'
}
function view(i){
 active=(i+shots.length)%shots.length
 const offset=active-active%groupSize
 const [name,desc,a,b,large,material]=shots[active]
 const left=hours?shots[active][2+4*pairing+reference()]:weather?shots[active][pairing?2:5]:pairing===2?material:a
 const right=hours?shots[active][2+4*pairing+hour]:weather?shots[active][2+pairing]:pairing===1?material:b
 $('old').src=left
 $('fresh').src=right
 if($('materials')){
  $('old').alt=$('left').textContent=$('singleLeft').textContent=shots[active][5]
  $('fresh').alt=$('right').textContent=$('singleRight').textContent=shots[active][6]
  $('sourceLeft').href=left
  $('sourceRight').href=right
 }else if(weather) $('original').href=right
 else if(material){
  $('sourceLeft').href=left
  $('sourceRight').href=right
 }else $('original').href=large
 const prefix=grouped && !document.body.classList.contains('circuit')?(offset?'Alt + Shift + ':'Alt + '):''
 $('caption').textContent=prefix+(active-offset+firstKey)+'　'+desc
 if(grouped){
  $('tour').setAttribute('aria-pressed',offset>0)
  $('closeup').setAttribute('aria-pressed',offset===0)
 }
 for(let j=0;j<groupSize;j++){
  const button=$('tabs').children[j]
  button.textContent=shots[offset+j][0]
  button.setAttribute('aria-pressed',offset+j===active)
  button.onclick=()=>view(offset+j)
 }
}
for(let j=0;j<groupSize;j++){
 const button=document.createElement('button')
 button.setAttribute('data-key',j+firstKey)
 $('tabs').append(button)
}
range.oninput=()=>cut(range.value)
function drag(e){
 const frame=range.getBoundingClientRect()
 cut(Math.max(0,Math.min(100,100*(e.clientX-frame.left)/frame.width)))
}
range.onpointerdown=e=>{
 e.preventDefault()
 range.focus({preventScroll:true})
 range.setPointerCapture(e.pointerId)
 drag(e)
}
range.onpointermove=e=>{if(range.hasPointerCapture(e.pointerId))drag(e)}
window.onkeydown=e=>{
 if(e.ctrlKey||e.metaKey||e.altKey)return
 if(hours&&e.key.toLowerCase()==='t')daylight((hour+(e.shiftKey?3:1))%4)
 if(weather&&e.key==='0')forecast((pairing+1)%4)
 if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();view(active+(e.key==='ArrowLeft'?-1:1))}
 if(/^[1-9]$/.test(e.key)&&Number(e.key)>=firstKey)view(active-active%groupSize+Number(e.key)-firstKey)
}
if($('materials')){view(0);cut(50)}
else if(weather){
 Array.from(weather.children).forEach((b,i)=>b.onclick=()=>forecast(i))
 if(hours){
  Array.from(hours.children).forEach((b,i)=>b.onclick=()=>daylight(i))
  daylight(hour)
 }else forecast(0)
}else if(shots[0][5]){compare(0);cut(50)}
else{view(grouped?groupSize:0);cut(34)}
</script></body></html>"""


def build(folder, output, summer=False, natural=False, circuit=None, weather=False, day=False, materials=None):
    shots = []
    modes = ("old", "new", "material") if natural else ("old", "new")
    settings = NATURAL if natural else SUMMER if summer else VENUE
    views = SUMMER_VIEWS if summer or natural else VIEWS
    if weather or day:
        settings, views, modes = WEATHER, WEATHER_VIEWS, ("clear", "overcast", "rain", "snow")
        if day:
            settings = DAY
            modes = [f"{w}-{h}" for w in modes for h in ("dawn", "noon", "dusk", "night")]
    if circuit:
        settings = CIRCUIT
        views = [("glass", "窗边席", "窗框、看台倒影与座椅"),
                 ("steps", "阶梯席", "座椅、过道和层间挑檐"), VIEWS[4],
                 *SUMMER_VIEWS, *VIEWS[9:16], VIEWS[0], VIEWS[2]]
    if materials:
        settings = MATERIALS
        views = [(pair[2], *pair[:2]) for pair in MATERIAL_PAIRS]
    for index, (key, label, desc) in enumerate(views):
        if materials:
            pair = MATERIAL_PAIRS[index]
            if len(pair) == 3:
                images = [root / (key+".png") for root in (materials, folder)]
                labels = [settings["OLD"], settings["NEW"]]
            else:
                images = [folder / "Materials" / (name+".png") for name in pair[2:4]]
                labels = pair[4:]
        elif circuit:
            path = Path(f"{key}-new.png") if (folder / f"{key}-new.png").exists() else Path("Circuit", key+".png")
            images = [circuit / path, folder / path]
        else:
            images = [folder / f"{key}-{mode}.png" for mode in modes]
        data = [image.read_bytes() for image in images]
        if any(len(img) < 24 or not img.startswith(b"\x89PNG\r\n\x1a\n") for img in data):
            raise ValueError(f"Unreadable capture for {key}")
        shapes = [struct.unpack(">II", image[16:24]) for image in data]
        if len(set(shapes)) != 1 or len(set(data)) != len(data):
            raise ValueError(f"Invalid comparison for {key}")
        if not (weather or day):
            large = folder.parent / "QHD" / images[1].name
            images.insert(2, large if not (natural or circuit or materials) and large.exists() else images[1])
        shots.append([label, desc, *(Path(os.path.relpath(p, output.parent)).as_posix() for p in images)])
        if materials:
            shots[-1].extend(labels)
    encoded = json.dumps(shots, ensure_ascii=False).replace("<", r"\u003c")
    links = ('<div id="sources"><a id="sourceLeft" target="_blank" rel="noopener">左侧原图</a>'
             '<a id="sourceRight" target="_blank" rel="noopener">右侧原图</a></div>')
    page = HTML.replace("__LINKS__", links if natural or materials else "")
    if weather or day:
        page = page.replace('onclick="cut(50)"', 'id="half" onclick="cut(range.value>0?0:50)"')
        tip = "按 T 切换时段，按 0 切换天气。" if day else "点选天气，或按 0 轮换。"
        page = page.replace("左右拖动分隔线比较两版。", tip+"左右拖动图片对比。")
        page = page.replace("查看__NEW__原图", "查看当前原图")
    if circuit:
        page = page.replace("cut(34)", "cut(50)").replace("按 __FIRST__ 至 9 直接选择", "按 1 至 9 选择本页机位")
    for key, value in settings.items():
        page = page.replace(f"__{key}__", value)
    output.write_text(page.replace("__SHOTS__", encoded), encoding="utf-8")


if __name__ == "__main__":
    parser = ArgumentParser()
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--summer", action="store_true", help="compare six -summer-check views")
    mode.add_argument("--natural", action="store_true", help="compare six -natural-check triplets")
    mode.add_argument("--circuit", type=Path, metavar="BEFORE", help="compare two -natural-check -circuit-shots runs")
    mode.add_argument("--weather", action="store_true", help="compare -weather-check -weather-shots forecasts")
    mode.add_argument("--day", action="store_true", help="compare -day-check -day-shots times and weather")
    mode.add_argument("--materials", type=Path, metavar="BEFORE", help="compare two Views folders and inspect -material-shots")
    parser.add_argument("captures", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    build(args.captures, args.output, args.summer, args.natural, args.circuit, args.weather, args.day, args.materials)
