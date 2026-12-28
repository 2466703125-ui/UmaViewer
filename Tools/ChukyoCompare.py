"""Offline comparison built directly from native-size Player screenshots."""
from pathlib import Path
import csv
import json
import struct
import sys

src = Path(__file__).resolve().parents[1]
qa = src.parent / "Course-Test" / "Chukyo"
version = int(sys.argv[1]) if len(sys.argv)>1 else 6
current = f"Near{version}d12"
baseline = qa / "原始近景-4b84f1c"
title = "中京近景优化对照" if version == 6 else f"中京近景优化对照-{version}"
review = f"中京实跑与机位-{version}.html"
groups, views = [], []


def link(path):
    with path.open("rb") as stream:
        header = stream.read(24)
    if header[:8] != b"\x89PNG\r\n\x1a\n" or struct.unpack(">II", header[16:]) != (2560, 1440):
        raise ValueError(f"Not a 2K Player image: {path}")
    return path.relative_to(qa).as_posix()


def pair(section, name, sub, old, new, before="优化前"):
    if section not in groups:
        groups.append(section)
    views.append(dict(group=groups.index(section), label=name, note=sub, a=link(old), b=link(new), before=before))


close = [
    ("砂道旁服务路", "沿内栏看排水盖板、路面裂纹和另一侧的混凝土路缘。"),
    ("黄屋与绿篱", "比较屋面压条、砖角、木窗和绿篱顶部的轮廓。"),
    ("马圈前庭", "看门窗进深、墙脚、橡胶垫以及砂地与混凝土的分界。"),
    ("排水格栅", "低机位看两列格栅、固定件和渐入的砂尘。"),
    ("路缘石", "路缘的倒角和分段贴合原有坡度。"),
    ("绿篱叶片", "近处叶簇立体伸出，长边和顶部使用相同的叶片尺度。"),
    ("长屋门窗", "墙体原有占地上增加窗台、砖角、灯、门把手和屋面分层。"),
    ("绿白门厅", "比较门厅分格、包边、玻璃和檐下的明暗。"),
    ("围场橡胶垫", "留意地垫防滑点、接缝和外围排水。"),
    ("大屏下方", "计时屏下方的树篱、草地与硬质铺装。"),
    ("攀爬绳塔", "绳塔接头、锚脚和游乐区彩色地垫。"),
    ("活动舞台", "门板、立缝和两侧阶梯。现状按关闭处理。"),
    ("外沿钢板墙", "检查远处整体轮廓和近处的压型肋。"),
    ("西门服务房", "立面分格、卷帘、玻璃与前方铺装。"),
    ("西楼与树冠", "在树冠下观察近处枝叶和背后的墙面。"),
    ("过车廊", "比较挡板、屋面、格栅和地砖。"),
    ("骑乘接待处", "带开敞柱棚的附属建筑保留原有通行口。"),
    ("东侧设备房", "檐下压缝、门框和成组通风百叶。"),
    ("大屏附楼", "观察窗沿、落水管、卷帘和柱脚。"),
    ("西侧库房内部", "从原有开口看坡口、屋架照明和卷帘。"),
    ("旗杆斜坡花坛", "保留原有标识位置，查看植物层次和边缘。"),
    ("花钟", "径向花床、钟轴、时针和数字。表盘固定在场景的原有时刻。"),
]
checks = [
    ("前场铺装", "排除铺装误判成马道坡面造成的黑块。"),
    ("内场弯道接缝", "检查导向带和蓝灰砖是否贯通坡口，观察入口顶部的封边。"),
    ("展车侧坡口", "公园道的坡面导向和两侧排水。"),
    ("东侧马道", "按实际坡面宽度定位两侧边沟。"),
    ("西侧马道", "检查下降段、地砖和墙脚。"),
    ("大屏西坡口", "看铺砖是否连贯，边沟是否紧贴墙面。"),
    ("回场坡口", "核对狭窄入口和通道的铺装宽度。"),
    ("马圈场坪接缝", "按整片前庭的边界分配材质，避免在同一面上切换。"),
]
with (src/"Tools/ChukyoPlans/Near/shots.csv").open(encoding="utf-8-sig") as f:
    shots = [r["name"] for r in csv.DictReader(f)]
near = [s for s in shots if s.startswith("near")]
fixes = [s for s in shots if s.startswith("check-")]
for i, (shot, (name, note)) in enumerate(zip(near, close, strict=True)):
    group = "反馈机位" if i<3 else "近看材质" if i<9 else "内场与外沿"
    file = "view-" + shot + ".png"
    pair(group, name, note, baseline/file, qa/current/file)

for key, label, rows in [
    ("Park","通道与绿地",[
        ("view-park-mouth","公园道入口"),("view-park-curve","内场侧坡口"),("view-under-turf","跑道下方"),
        ("view-horse-cross","地下马道"),("view-pony","小马围场"),("view-stage","内场游乐区"),
        ("view-board","计时屏"),("view-town","城市远景")]),
    ("Stands","看台与展车",[
        ("view-winners-view","胜马回场廊"),("view-horse-ramp","亮相圈马道"),("view-panorama-station","展车站棚"),
        ("view-panorama-platform","木站台"),("view-panorama-cabin","展车内部"),("view-paddock-low","亮相圈广场"),
        ("view-paddock-high","亮相圈俯视"),("view-ticket-hall","首层大厅"),("view-glass-hall","玻璃观赛席"),
        ("view-food-hall","餐饮区"),("view-pegasus-box","飞马馆五层"),("view-chukyo-stand","主看台全景")]),
    ("Tracks","全场与天气",[
        ("overview","场区俯瞰"),("finish-weather-0","晴天"),("finish-weather-1","阴天"),
        ("finish-weather-2","雨天"),("finish-weather-3","降雪"),("finish-rain-night","雨夜")]),
]:
    for stem, name in rows:
        note = {"view-winners-view":"玻璃后方新增坡道挡墙，遮住原本漏出的天空。",
                "view-town":"保留测量地形和街区轮廓，补充树冠层次与远处窗格。",
                "view-panorama-platform":"木纹与板缝按站台长边铺设，站棚增加压缝细节。"
                }.get(stem,"使用相同的固定镜头。天气粒子和动态屏幕的显示时刻会有差别。")
        pair(label, name, note, qa/f"{key}3d12"/(stem+".png"), qa/f"{key}{version}d12"/(stem+".png"))
for shot, (name, note) in zip(fixes,checks,strict=True):
    file = "view-" + shot + ".png"
    pair("接缝复查", name, note, qa/"NearP3Check"/file, qa/current/file, "修正前 · 第四轮")

walks = [("near-service-out-mid-1","服务路"),("near-hedge-out-mid-1","绿篱外侧"),
         ("near-lodge-out-mid-1","长屋窄道"),("near-hedge-back-mid-2","雨天返程"),
         ("near-yard-out-mid-1","马圈前庭"),("west-depot-out-mid-2","西侧库房")]
pictures = "".join(f'<a href="{link(qa/current/(shot+".png"))}" target="_blank"><img loading="lazy" src="{current}/{shot}.png" alt="{label}">{label}　↗</a>' for shot,label in walks)
page = """<!doctype html>
<html lang="zh-CN"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<title>中京竞马场 · 同机位对照</title>
<style>
*{box-sizing:border-box}
:root{--pine:#113f35;--paper:#f1f3ed;--quiet:#4d6a61;--rule:#d6dfd6;--gold:#f5d389}
body{margin:0;font:15px/1.5 "Microsoft YaHei UI",sans-serif;background:var(--paper);color:var(--pine)}
a{color:inherit;text-underline-offset:4px}
main,header>div{max-width:1552px;padding:0 clamp(14px,3vw,46px);margin:auto}
header{color:white;background:var(--pine)}
.bar,header>div,.btns,footer{display:flex;align-items:center;gap:8px;flex-wrap:wrap}
header>div,.bar,footer{justify-content:space-between}
header>div{min-height:67px;padding-block:12px}
header b{letter-spacing:.06em;font-size:22px}
header span{font-weight:400;font-size:13px;color:#dce8df}
header em{font-style:normal;font-size:13px;letter-spacing:.08em;color:var(--gold)}
h1,h2,p{margin:0}h1{font-size:24px;letter-spacing:.045em}h2{font-size:21px}
small,footer{font-size:13px;color:var(--quiet)}#counter{font-variant-numeric:tabular-nums}
button,select{background:white;border-radius:5px;border:1px solid var(--rule);padding:7px 12px;color:var(--pine);font:inherit;cursor:pointer}
button:hover,select:hover{border-color:#61877c}button.active{background:var(--pine);color:white}
.bar{margin:15px 0}.bar h1{margin:0 14px 0 0}#note{color:var(--quiet)}
#screen{position:relative;background:#182e27;overflow:hidden;border-radius:6px;box-shadow:0 6px 20px #1d35281c;aspect-ratio:16/9;max-height:76vh;margin:auto;width:100%;max-width:135.1vh;touch-action:pan-y;cursor:ew-resize;user-select:none}
#screen img{width:100%;height:100%;object-fit:contain;position:absolute;inset:0;pointer-events:none}
#old{clip-path:inset(0 calc(100% - var(--at)) 0 0)}
#divide{position:absolute;left:var(--at);top:0;bottom:0;width:2px;background:white;box-shadow:0 0 3px #102921;transform:translateX(-50%)}
#divide b{position:absolute;top:50%;left:50%;transform:translate(-50%,-50%);width:44px;height:44px;text-align:center;line-height:38px;font-size:21px;background:var(--pine);color:white;border:2px solid white;border-radius:55px}
#screen span{position:absolute;top:15px;left:15px;z-index:1;padding:6px 12px;font-size:13px;color:white;border-radius:3px;background:#102822d9}
#screen #right{left:auto;right:15px;background:#105442ef}
#range{position:absolute;opacity:0;inset:0;width:100%;height:100%;margin:0;cursor:ew-resize}
#screen:focus-within{outline:3px solid #b78631;outline-offset:2px}#error{color:#ffdab1;position:absolute;z-index:3;top:45%;width:100%;text-align:center}
#pick{min-width:210px}#group{color:var(--quiet)}.switch button{font-size:14px}
.under{border-bottom:1px solid #ced8cf;padding-bottom:18px;margin-bottom:24px}
#walks{display:grid;grid-template-columns:repeat(3,1fr);gap:18px;margin:16px 0 28px}
#walks a{text-decoration:none;font-size:14px}#walks img{aspect-ratio:16/9;display:block;border-radius:4px;width:100%;margin-bottom:6px}
footer{border-top:1px solid var(--rule);padding-block:15px 30px}
@media(max-width:820px){header b{font-size:18px}.bar{margin:11px 0}#walks{grid-template-columns:repeat(2,1fr)}button,select{font-size:13px;padding:7px}#pick{min-width:140px}#screen span{font-size:12px;top:6px;left:6px;padding:4px}#screen #right{right:6px}#divide b{width:34px;height:34px;line-height:28px}h1{font-size:20px}}
</style></head><body>
<header><div><b>中京竞马场　<span>同机位对照　 /　 10007</span></b><em>2560 × 1440　　DX12　　@COUNT@ 组</em><a href="@REVIEW@">查看角色轨迹与性能记录 ↗</a></div></header>
<main><div class="bar">
<div class="btns"><select id="group" aria-label="区域"></select><select id="pick" aria-label="选择机位"></select></div>
<div class="btns switch"><button data-set="100">优化前</button><button data-set="50">拖动对照</button><button data-set="0">优化后</button></div>
<div class="btns"><button id="prev" aria-label="前一机位">←</button><small id="counter"></small><button id="next" aria-label="后一机位">→</button></div>
</div>
<div id="screen" style="--at:50%">
<img id="new" alt="优化后的中京"><img id="old" alt="优化前的中京">
<span id="left"></span><span id="right">优化后</span><div id="divide"><b>‹ ›</b></div>
<input type="range" min="0" max="100" value="50" id="range" aria-label="左侧旧版占比">
<div id="error" hidden>请将本页与截图目录保存在一起</div>
</div>
<div class="bar under"><div><h1 id="title"></h1><p id="note"></p></div>
<div class="btns"><a id="a" target="_blank">前版原图 ↗</a>　<a id="b" target="_blank">新版原图 ↗</a></div></div>
<div class="bar"><h2>近景实跑</h2><a href="@CURRENT@/routes.csv">路线记录 CSV ↗</a></div>
<p>用角色沿服务路、绿篱外侧、长屋窄道、马圈前庭和西库房各跑一趟往返。下图取自实际运动过程，点击打开原图。</p>
<div id="walks">@PICTURES@</div>
<footer><div>上方为固定机位，前三组按反馈截图估算取景。接缝复查对照第四轮，其余对照 4b84f1c。<br>用键盘 ← → 换机位，聚焦分隔条后可用方向键微调对比比例。</div>
<a href="audit-@VERSION@.json">原始复核结果 ↗</a></footer></main>
<script>
const list=@VIEWS@, groups=@GROUPS@, e=id=>document.getElementById(id);
const picker=e('pick'), group=e('group'), range=e('range'), screenEl=e('screen');
let pos=1;
groups.forEach((label,id)=>group.add(new Option(label,id)));
function split(x){
  const n=Number(x);
  range.value=n;
  screenEl.style.setProperty('--at',n+'%');
  e('left').hidden=n<17;
  e('right').hidden=n>84;
  e('divide').hidden=n===0||n===100;
  document.querySelectorAll('[data-set]').forEach(t=>t.classList.toggle('active',n===Number(t.dataset.set)));
}
function show(k){
  pos=(k+list.length)%list.length;
  const v=list[pos];
  group.value=v.group;
  picker.replaceChildren();
  list.forEach((item,i)=>{if(item.group===v.group)picker.add(new Option(String(i+1).padStart(2,'0')+'　'+item.label,i))});
  picker.value=pos;
  e('error').hidden=true;
  e('old').src=v.a;e('new').src=v.b;
  e('left').textContent=v.before;
  e('a').href=v.a;e('b').href=v.b;
  e('counter').textContent=String(pos+1).padStart(2,'0')+' / '+list.length;
  e('title').textContent=v.label;
  e('note').textContent=v.note;
  location.hash=String(pos+1);
}
e('old').onerror=e('new').onerror=()=>{e('error').hidden=false};
picker.onchange=()=>show(+picker.value);
group.onchange=()=>show(list.findIndex(i=>i.group===+group.value));
range.oninput=()=>split(range.value);
e('prev').onclick=()=>show(pos-1);e('next').onclick=()=>show(pos+1);
document.querySelectorAll('[data-set]').forEach(t=>t.onclick=()=>split(t.dataset.set));
document.addEventListener('keydown',event=>{
  if(event.target.matches('select,input'))return;
  if(event.key==='ArrowLeft')show(pos-1);
  if(event.key==='ArrowRight')show(pos+1);
});
function useHash(){
  const x=Number(location.hash.slice(1));
  if(Number.isInteger(x)&&x>0&&x<=list.length)return x-1;
  return 1;
}
window.onhashchange=()=>{if(useHash()!==pos)show(useHash())};
show(useHash());split(50);
</script></body></html>"""
for key,value in dict(VIEWS=json.dumps(views,ensure_ascii=False),GROUPS=json.dumps(groups,ensure_ascii=False),
                      COUNT=len(views),PICTURES=pictures,VERSION=version,REVIEW=review,CURRENT=current).items():
    page=page.replace("@"+key+"@",str(value))
out = qa/(title+".html")
out.write_text(page,encoding="utf8")
print(out, len(views), "pairs,", len(walks), "motion pictures")
