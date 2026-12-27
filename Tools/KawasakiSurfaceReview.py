"""Pair two outputs from KawasakiSurfaceCheck.py --plan by their complete camera rows."""

import argparse
import csv
import json
from pathlib import Path
from urllib.parse import quote

from KawasakiSurfaceCheck import audit

# All rects are 16:9 crops of the two original 2560 x 1440 renders.
views = [
    (
        "卖店和楼梯",
        "shop",
        15,
        [405, 106, 1520, 855],
        "留意柜台右边的收口、1F 牌左右两侧和楼梯右边的深色立边。",
    ),
    (
        "坡道出口",
        "cap",
        15,
        [1010, 585, 1440, 810],
        "检查雨棚外沿至草坪上原来两道白线的位置。护栏下沿保留了实际的矮墙。",
    ),
    ("草坪边界", "field", 9, [0, 470, 1680, 945], "从接近角色视线的高度看通道上方，步道和草坪连续过渡。"),
    (
        "贴地近景",
        "low",
        1,
        [665, 792, 1136, 639],
        "镜头高 47 厘米。观察近草的轮廓、叶片方向与远处的草色。",
    ),
    ("内场全景", "grass", 1, [320, 354, 1920, 1080], "从草地向看台望去，比较近、中、远三个距离。"),
    (
        "500 米牌",
        "post-edge",
        3,
        [784, 439, 992, 558],
        "两块互相穿插的圆牌改为一块双面牌。斜向观察数字 5 的轮廓。",
    ),
    ("弯道视角", "post", 5, [915, 428, 800, 450], "沿赛道看距离牌，数字正面朝向来向。"),
    ("商场招牌", "mall-sign", 0, [380, 220, 2112, 1188], "从步行高度仰视，检查整行文字和灯箱边缘。"),
]
labels = [
    "楼梯右侧",
    "楼梯左侧",
    "卖店侧板",
    "柜台正面（参照）",
    "近侧墙顶",
    "远侧墙顶",
    "路面",
    "旁侧草地（参照）",
]


def build(before, after, target):
    if before.parent != target.parent or after.parent != target.parent:
        raise ValueError("Save the page beside its two capture directories")

    def cameras(folder):
        with (folder / "views.csv").open(encoding="utf-8-sig") as f:
            return {r["name"]: r for r in csv.DictReader(f, strict=True)}

    old, new = cameras(before), cameras(after)
    for _, key, count, *_ in views:
        for i in range(max(1, count)):
            name = f"{key}-{i:02d}" if count else key
            if old[name] != new[name]:
                raise ValueError(f"Camera mismatch at {name}")
            for folder in (before, after):
                if not (folder / (name + ".png")).is_file():
                    raise FileNotFoundError(name)
    a, b = audit(before), audit(after)
    rows = [[label, a[k]["fraction"], b[k]["fraction"]] for label, k in zip(labels, a)]
    data = json.dumps(
        dict(views=views, paths=[quote(before.name), quote(after.name)], rows=rows), ensure_ascii=False
    ).replace("<", "\\u003c")
    target.write_text(page.replace("__DATA__", data), encoding="utf-8")


page = """<!doctype html><html lang="zh-CN"><meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>川崎竞马场 · 修订对照</title>
<style>
*{box-sizing:border-box}body{margin:0;background:#f3f6f3;color:#162e34;font:15px/1.6 system-ui,"Microsoft YaHei",sans-serif}
main{width:min(94%,1470px);margin:26px auto}header,nav,.controls,section,figure>div{display:flex;align-items:center;gap:10px;flex-wrap:wrap}
header,figure>div{justify-content:space-between}h1,h2,p,figure{margin:0}h1{font-size:clamp(24px,2.7vw,37px);letter-spacing:.02em}
small{letter-spacing:.18em;color:#007961;font-size:12px;font-weight:750}h2{font-size:20px}
button,a{cursor:pointer;color:#156150}a{text-underline-offset:3px}button{border:1px solid #bdcfc9;border-radius:7px;background:white;padding:7px 14px;font:inherit}
button:hover{border-color:#12694f}button[aria-pressed=true],#play{color:white;background:#11634f;border-color:#11634f}
nav{margin:20px 0 12px}p{color:#48646b}.images{display:grid;grid-template-columns:1fr 1fr;gap:14px;margin-top:10px}
figure{border:1px solid #cfdbd8;background:white;border-radius:12px;overflow:hidden}figure>div{padding:9px 13px}figure+figure b{color:#007555}
canvas{display:block;width:100%;background:#163434;aspect-ratio:16/9}.controls{margin:15px 0 26px}input{flex:1;min-width:80px;accent-color:#11634f}
output,td{font-variant-numeric:tabular-nums}output{min-width:65px}#play{min-width:95px}
section{align-items:flex-start;background:white;border-radius:12px;padding:19px 24px;gap:24px}
article{flex:2;min-width:260px}article p{margin:9px 0}table{flex:3;min-width:260px;border-collapse:collapse}th,td{padding:5px 9px;text-align:right;border-bottom:1px solid #e3ece7}
th:first-child,td:first-child{text-align:left}td:last-child{color:#067351;font-weight:bold}th{font-size:13px;color:#47665d}
@media(max-width:700px){.images{grid-template-columns:1fr}section{padding:15px}nav{gap:5px}button{font-size:14px;padding:6px 9px}}
</style>
<main>
<header><div><small>KAWASAKI　/　10103</small><h1>川崎竞马场 · 同机位对照</h1></div><p>Windows Player　·　2560 × 1440　·　DX11</p></header>
<nav aria-label="选择拍摄位置"></nav><p id="caption"></p>
<div class="images">
<figure><div><b>修订前</b><a target="_blank">查看原图</a></div><canvas width="1280" height="720"></canvas></figure>
<figure><div><b>修订后</b><a target="_blank">查看原图</a></div><canvas width="1280" height="720"></canvas></figure>
</div>
<div class="controls"><button id="play">播放横移</button><input id="frame" type="range" min="0" aria-label="移动相机"><output></output><button id="crop">查看全景</button></div>
<section><article><h2>横移时有多少采样点明显变色？</h2>
<p>在卖店、坡道各拍 15 帧。用相机坐标、方向和视场角算出同一批地点在每一帧的像素位置。每个区域取 639 个点，前后两帧逐一比较，共 8,946 次。</p>
<p>任一颜色通道的变化超过 32 级（满值 255）计一次。比例越低越稳定。参照区用来显示正常表面在相同条件下的变化。草叶会受风影响。</p>
<p>横移为检查用相机逐帧采样。两侧使用相同视角、时段和天气。数值仅覆盖表中列出的区域。</p></article>
<table><thead><tr><th>取样区</th><th>修订前</th><th>修订后</th></tr></thead><tbody></tbody></table></section>
</main>
<script>
const {views,paths,rows}=__DATA__, $=id=>document.getElementById(id)
const frame=$('frame'), play=$('play'), crop=$('crop'), nav=document.querySelector('nav')
const canvases=[...document.querySelectorAll('canvas')], files=[...document.querySelectorAll('figure a')]
let scene=0,timer=null,step=1,full=false,cache=new Map(),update=0
function stop(){clearInterval(timer);timer=null;play.textContent='播放横移'}
function load(path){
 if(!cache.has(path)){
  let im=new Image();im.src=path
  cache.set(path,im.decode().then(()=>im))
 }
 return cache.get(path)
}
async function show(){
 const token=++update, [,name,n,box]=views[scene], i=Number(frame.value)
 const src=paths.map(folder=>folder+'/'+name+(n?'-'+String(i).padStart(2,'0'):'')+'.png')
 const rect=full?[0,0,2560,1440]:box
 try{
  const pair=await Promise.all(src.map(load))
  if(token!==update)return
  pair.forEach((im,k)=>{
   const c=canvases[k]
   c.width=rect[2]; c.height=rect[3]
   c.getContext('2d').drawImage(im,...rect,0,0,c.width,c.height)
   files[k].href=src[k]
  })
  document.querySelector('output').textContent=(i+1)+' / '+Math.max(1,n)
 }catch(e){
  if(token!==update)return
  stop();$('caption').textContent='无法读取图片。请把两个截图目录和本页放在同一目录。'
 }
}
function select(s){
 stop();cache.clear();scene=s;step=1
 const [,,n,,hint]=views[s]
 Array.from(nav.children).forEach((b,k)=>b.setAttribute('aria-pressed',String(s===k)))
 frame.disabled=play.disabled=n<=1;frame.max=Math.max(0,n-1);frame.value=Math.floor(n/2)
 $('caption').textContent=hint;show()
}
play.onclick=()=>{
 if(timer){stop();return}
 play.textContent='暂停'
 timer=setInterval(()=>{
  if(document.hidden)return
  let i=Number(frame.value)
  if(i>=Number(frame.max))step=-1
  if(i<=0)step=1
  frame.value=i+step;show()
 },160)
}
crop.onclick=()=>{full=!full;crop.textContent=full?'查看细节':'查看全景';show()}
frame.oninput=()=>{stop();show()}
views.forEach(([title],k)=>{
 const b=document.createElement('button')
 b.textContent=title;b.onclick=()=>select(k);nav.append(b)
})
rows.forEach(row=>{
 const tr=document.querySelector('tbody').insertRow()
 row.forEach(val=>tr.insertCell().textContent=typeof val==='number'?(100*val).toFixed(2)+'%':val)
})
select(0)
</script></html>"""

if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    if args.output.suffix.lower() != ".html":
        parser.error("Choose an HTML output filename")
    build(args.before, args.after, args.output)
