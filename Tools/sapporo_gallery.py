"""Build a local side-by-side gallery from the JP or TW -venue-check captures."""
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

HTML = """<!doctype html>
<html lang="zh-CN"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>札幌竞马场 · 全场实机对照</title>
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
@media(max-width:720px){body{font-size:13px}h1{font-size:21px}#tabs button{flex-basis:18%;font-size:13px}button{padding:6px 8px}}
</style>
<main>
<header><div><small>SAPPORO &nbsp; / &nbsp; 10001</small><h1>札幌竞马场</h1></div>
<nav><button id="tour" onclick="view(9)">全场巡视</button><button id="closeup" onclick="view(0)">近景细节</button></nav></header>
<nav id="tabs"></nav>
<div id="shot"><img id="fresh" alt="全场写实版"><img id="old" alt="精细版">
<span id="left">精细版</span><span id="right">全场写实版</span><div id="handle"></div>
<input id="split" type="range" min="0" max="100" value="34" step=".1" aria-label="左右拖动比较同一机位"></div>
<footer><strong id="caption"></strong>
<nav><button onclick="cut(100)">精细版</button><button onclick="cut(50)">对半看</button><button onclick="cut(0)">全场写实版</button></nav></footer>
<p>拖动分隔线比较两版。按左右方向键切换机位，按 1 至 9 跳转组内机位。点击<a id="original" target="_blank" rel="noopener">打开写实版原图</a>查看细节。图片与预览版放在一起，请保留相对目录。</p>
<p>查看器内按 F8 查看游戏原景，F9 切换精细版与全场写实版，F10 显示或隐藏观众。建筑与植被参考 <a href="https://www.jra.go.jp/facilities/race/sapporo/rcmap/">JRA 设施资料</a>，材质使用 <a href="https://polyhaven.com/license">Poly Haven CC0 纹理</a>。周边街区和部分构件为示意设计。</p>
</main>
<script>
const shots=__SHOTS__, $=id=>document.getElementById(id), range=$('split')
let active=9
function cut(v){
 range.value=v
 $('shot').style.setProperty('--cut',v+'%')
 $('handle').hidden=v==0||v==100
 $('left').hidden=v<16
 $('right').hidden=v>84
}
function view(i){
 active=(i+shots.length)%shots.length
 const offset=active<9?0:9
 const [name,desc,a,b,large]=shots[active]
 $('old').src=a
 $('fresh').src=b
 $('original').href=large
 $('caption').textContent=(offset?'Alt + Shift + ':'Alt + ')+(active%9+1)+'　'+desc
 $('tour').setAttribute('aria-pressed',offset===9)
 $('closeup').setAttribute('aria-pressed',offset===0)
 for(let j=0;j<9;j++){
  const button=$('tabs').children[j]
  button.textContent=shots[offset+j][0]
  button.setAttribute('aria-pressed',offset+j===active)
  button.onclick=()=>view(offset+j)
 }
}
for(let j=0;j<9;j++) $('tabs').append(document.createElement('button'))
range.oninput=()=>cut(range.value)
range.onpointerdown=e=>range.setPointerCapture(e.pointerId)
range.onpointermove=e=>{if(range.hasPointerCapture(e.pointerId))cut(Math.max(0,Math.min(100,100*(e.clientX-range.getBoundingClientRect().left)/range.offsetWidth)))}
window.onkeydown=e=>{
 if(e.key==='ArrowLeft'||e.key==='ArrowRight'){e.preventDefault();view(active+(e.key==='ArrowLeft'?-1:1))}
 if(/^[1-9]$/.test(e.key))view((active<9?0:9)+Number(e.key)-1)
}
view(9);cut(34)
</script></html>"""


def build(folder, output):
    shots = []
    for key, label, desc in VIEWS:
        pair = [folder / f"{key}-{mode}.png" for mode in ("old", "new")]
        data = [image.read_bytes() for image in pair]
        if any(len(img) < 24 or not img.startswith(b"\x89PNG\r\n\x1a\n") for img in data):
            raise ValueError(f"Unreadable capture for {key}")
        shapes = [struct.unpack(">II", image[16:24]) for image in data]
        if shapes[0] != shapes[1] or data[0] == data[1]:
            raise ValueError(f"Invalid comparison for {key}")
        large = folder.parent / "QHD" / pair[1].name
        images = pair + [large if large.exists() else pair[1]]
        shots.append([label, desc, *(Path(os.path.relpath(p, output.parent)).as_posix() for p in images)])
    encoded = json.dumps(shots, ensure_ascii=False).replace("<", r"\u003c")
    output.write_text(HTML.replace("__SHOTS__", encoded), encoding="utf-8")


if __name__ == "__main__":
    parser = ArgumentParser()
    parser.add_argument("captures", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    build(args.captures, args.output)
