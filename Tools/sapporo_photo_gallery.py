"""Build a local gallery alongside the original Sapporo photo-mode PNGs."""
from argparse import ArgumentParser
import json
import os
from pathlib import Path
import struct
from urllib.parse import quote
from zlib import crc32


VIEWS = (
    ("track", "直道内栏", "日落", "沿着护栏看向远处，比较草叶边缘、栏杆接缝和斜照下的阴影。"),
    ("glass", "看台上层", "晴天正午", "观察窗框的细线、玻璃上的倒影和窗后的明暗层次。"),
    ("plaza", "入口广场", "雨夜", "对照灯光下的树影、铺砖纹理和湿地面上的反光。"),
)
MODES = ("before", "tour", "photo")


def check_png(path, size):
    """Check the PNG container and dimensions without re-encoding the capture."""
    data = memoryview(path.read_bytes())
    if data[:16] != b"\x89PNG\r\n\x1a\n\0\0\0\rIHDR" or len(data) < 33:
        raise ValueError("PNG 文件头无效")
    width, height = struct.unpack_from(">II", data, 16)
    if (width, height) != size:
        raise ValueError(f"需要 {size[0]} × {size[1]}，实际为 {width} × {height}")
    pos, pixels = 8, False
    while pos + 12 <= len(data):
        count, tag = struct.unpack_from(">I4s", data, pos)
        end = pos + 8 + count
        if end + 4 > len(data) or crc32(data[pos + 4:end]) != struct.unpack_from(">I", data, end)[0]:
            raise ValueError("PNG 数据不完整或校验失败")
        pos = end + 4
        if tag == b"IDAT" and count:
            pixels = True
        if tag == b"IEND":
            if pixels and count == 0:
                return
            break
    raise ValueError("PNG 缺少图像数据或结束标记")


def build(captures, output):
    captures, output = Path(captures).resolve(), Path(output).resolve()
    if not captures.is_dir():
        raise ValueError(f"找不到截图目录 {captures}")
    if output.suffix.lower() not in (".html", ".htm"):
        raise ValueError("输出文件需要使用 .html 或 .htm 扩展名")
    errors = []

    def source(name, size=(1280, 720)):
        path = captures / (name + ".png")
        try:
            check_png(path, size)
        except FileNotFoundError:
            errors.append(f"{path.name}  缺少截图")
        except (OSError, ValueError) as exc:
            errors.append(f"{path.name}  {exc}")
        # file:// treats spaces, '#' and '%' in directory names as URL syntax.
        return quote(Path(os.path.relpath(path, output.parent)).as_posix(), safe="/")

    shots = [
        dict(title=title, light=light, caption=caption,
             files={mode: source(f"{key}-{mode}") for mode in MODES})
        for key, title, light, caption in VIEWS
    ]
    original = source("track-4k", (3840, 2160))
    if errors:
        raise ValueError("无法生成图集，请检查以下文件\n  " + "\n  ".join(errors))
    page = HTML.replace("__VIEWS__", json.dumps(shots, ensure_ascii=False).replace("<", r"\u003c"))
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(page.replace("__ORIGINAL__", original), encoding="utf-8")


HTML = r"""<!doctype html>
<html lang="zh-CN">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>札幌竞马场 · 实时游览与拍照模式</title>
<style>
:root{color-scheme:dark;--ink:#f3efe6;--muted:#b9b1a5;--gold:#f6ca87;--line:#3d3831;--base:#141310}
*{box-sizing:border-box}
body{margin:0;background:radial-gradient(ellipse 80% 35% at 36% 0%,#272019,transparent),var(--base);
  color:var(--ink);font:14px/1.65 "Microsoft YaHei UI","PingFang SC",sans-serif}
main{width:min(95vw,clamp(1030px,calc(214vh - 418px),1580px));margin:auto;padding:21px 0 25px}
header,.identity,.pairs,.tools,.source,.frame-actions,.caption,.card-line,.instructions,.keys{
  display:flex;align-items:center}
header,.tools,.card-line{justify-content:space-between}
header{gap:20px;margin:0 0 18px}
.identity{gap:13px}
.mark{width:43px;color:var(--gold)}
h1{margin:0;font-size:25px;font-weight:600;line-height:1.3;letter-spacing:.07em}
.edition{font-size:12px;color:var(--muted);letter-spacing:.13em}
button,a{color:inherit;font:inherit;white-space:nowrap;cursor:pointer;text-decoration:none;touch-action:manipulation}
button{border:0;padding:0;background:none}
button:focus-visible,a:focus-visible{outline:2px solid var(--gold);outline-offset:4px}
button:hover,a:hover{color:var(--gold)}
.pairs{gap:6px;padding:4px;background:#13110ed9;border:1px solid var(--line);border-radius:9px}
.pairs button{color:var(--muted);padding:6px 17px;border-radius:5px}
.pairs button span{font-size:12px;margin:0 8px;opacity:.65}
.pairs button[aria-pressed=true]{background:var(--gold);color:#271d11;font-weight:600}
.pairs button:hover:not([aria-pressed=true]){color:var(--ink);background:#302a22}
.large{font-weight:600;color:var(--gold);border-bottom:1px solid #79603a;padding:5px 0;letter-spacing:.02em}
.large:hover{border-color:var(--gold);color:#fff}
.workspace{display:grid;grid-template-columns:22% minmax(0,1fr);gap:clamp(15px,1.6vw,28px)}
.views{display:flex;flex-direction:column;justify-content:space-between;gap:10px}
.views button{min-width:0;display:flex;flex-direction:column;gap:6px;color:var(--muted)}
.preview{width:100%;aspect-ratio:16/9;position:relative;display:block;overflow:hidden;border-radius:5px;background:#211e19}
.preview img{display:block;width:100%;height:100%;object-fit:cover;opacity:.72;transition:opacity .15s}
.preview:after{content:"";position:absolute;inset:0;border-radius:inherit;border:1px solid #ffffff1a}
.views button[aria-pressed=true] .preview:after{border:2px solid var(--gold)}
.views button:is(:hover,[aria-pressed=true]) img{opacity:1}
.views button[aria-pressed=true],.views button:hover{color:var(--gold)}
.number{position:absolute;top:8px;left:8px;padding:1px 7px;background:#16130fe6;color:#fff;
  border-radius:3px;font-size:12px;font-variant-numeric:tabular-nums}
.card-line{width:100%;font-weight:600;text-align:left;padding:0 1px}
.card-line small{font-weight:400;color:var(--muted);font-size:13px}
figure{margin:0;min-width:0}
#frame{--cut:50%;position:relative;overflow:hidden;isolation:isolate;aspect-ratio:16/9;
  background:#0d0b09;border-radius:6px;user-select:none}
#frame img,#split{position:absolute;inset:0;width:100%;height:100%;margin:0}
#frame img{display:block;pointer-events:none}
#left{clip-path:inset(0 calc(100% - var(--cut)) 0 0)}
.tag{position:absolute;top:15px;line-height:1.7;padding:4px 12px;background:#17130fd9;
  font-size:13px;letter-spacing:.06em;color:#fff6e5;border:1px solid #ffffff24;border-radius:4px}
#leftTag{left:15px}#rightTag{right:15px}
#rule{position:absolute;left:var(--cut);inset-block:0;width:2px;transform:translateX(-50%);
  background:#fff6e5;box-shadow:0 0 4px #120e0966;pointer-events:none}
#rule svg{position:absolute;top:50%;left:50%;transform:translate(-50%,-50%);width:43px;
  border-radius:50%;box-shadow:0 2px 9px #0006}
#split{opacity:0;cursor:ew-resize;touch-action:pan-y}
#frame:focus-within{outline:2px solid var(--gold);outline-offset:3px}
#error{position:absolute;inset:0;margin:0;padding:18% 7%;text-align:center;background:#211a15;color:var(--gold)}
.tools{margin-top:10px;gap:12px;flex-wrap:wrap}
.frame-actions,.source{gap:14px;font-size:13px;color:var(--muted)}
.frame-actions button,.source a{padding:2px 0}
.frame-actions button[aria-pressed=true]{color:var(--gold)}
.source a{color:var(--ink)}.source a:hover{color:var(--gold)}
.source span{font-size:12px;font-variant-numeric:tabular-nums}
.caption{gap:13px;color:var(--muted);margin:15px 0 6px}
.caption strong{font-weight:600;color:var(--ink);white-space:nowrap}
.caption strong:after{content:"";display:inline-block;height:.86em;margin-left:13px;
  border-right:1px solid #746551;vertical-align:-.05em}
.notes{display:grid;grid-template-columns:1.6fr 1fr;gap:30px;border-top:1px solid var(--line);
  padding-top:12px;margin-top:15px;color:var(--muted);font-size:13px}
.notes p{margin:0}.notes b{color:var(--ink);font-weight:500}
.notes a{color:var(--gold);margin-left:6px}
.instructions{gap:24px 30px;flex-wrap:wrap;margin-top:15px;font-size:12px;color:var(--muted)}
.keys{gap:8px 14px;flex-wrap:wrap}
.keys strong{color:var(--gold);font-weight:500}
.keys span{white-space:nowrap}
kbd{display:inline-block;min-width:20px;padding:1px 4px;background:#25221e;border:1px solid #4e483f;
  line-height:1.35;border-radius:3px;font:12px/1.35 Consolas,monospace;text-align:center;color:var(--ink)}
[hidden]{display:none!important}
@media(max-width:1040px){
  main{width:95vw;padding-top:16px}
  .pairs button{padding:6px 10px}.pairs button span{margin:0 4px}
  .caption{font-size:13px}.notes{gap:15px}
}
@media(max-width:845px){
  main{width:94vw}header{flex-wrap:wrap;gap:12px;margin-bottom:12px}
  .pairs{order:3;width:100%}.pairs button{flex:1;padding:6px 1px}
  .workspace{display:flex;flex-direction:column;gap:13px}
  .views{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:10px}
  .views button{gap:4px}.card-line{font-size:13px}.card-line small{font-size:12px}
  .notes{grid-template-columns:1fr;gap:6px}.instructions{gap:10px;margin-top:12px}
  .tools{gap:5px 12px}.caption{margin-top:10px}
}
@media(max-width:560px){
  main{width:94vw;padding-top:12px}.mark{width:34px}.identity{gap:8px}
  h1{font-size:20px}.edition,.large{font-size:11px}.pairs{gap:2px;font-size:12px}
  .views{gap:7px}.card-line{font-size:12px}.card-line small{font-size:11px}
  .number{top:4px;left:4px;font-size:11px;padding:0 4px}
  .tag{top:7px;padding:2px 6px;font-size:11px}#leftTag{left:7px}#rightTag{right:7px}
  #rule svg{width:32px}.tools{font-size:12px}
  .source,.frame-actions{gap:11px;font-size:12px}.source{width:100%;justify-content:space-between}
  .frame-actions{width:100%;justify-content:center;gap:24px}
  .caption{display:block}.caption strong{display:block;margin-bottom:3px}.caption strong:after{display:none}
  .notes{font-size:12px;margin-top:12px}.keys{gap:7px 10px}
}
@media(prefers-reduced-motion:reduce){*{transition:none!important}}
</style>
</head>
<body>
<main>
  <header>
    <div class="identity">
      <svg class="mark" viewBox="0 0 48 48" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true">
        <path d="M42 26a18 18 0 1 0-36 0M2 26h44M7 32h32M12 38h18"/>
        <circle cx="24" cy="19" r="5" fill="currentColor" stroke="none"/>
        <path d="M36 26C22 27 15 34 17 44M30 26C13 28 8 36 10 42"/>
      </svg>
      <div><h1>札幌竞马场</h1><div class="edition">第七阶段 · 同机位实机对照</div></div>
    </div>
    <nav class="pairs" id="pairs" aria-label="选择对照画面">
      <button>上版<span>／</span>实时</button>
      <button>实时<span>／</span>拍照</button>
      <button>上版<span>／</span>拍照</button>
    </nav>
    <a class="large" href="__ORIGINAL__" target="_blank" rel="noopener">直道日落 · 4K 原图 ↗</a>
  </header>
  <div class="workspace">
    <nav id="views" class="views" aria-label="选择机位"></nav>
    <figure>
      <div id="frame">
        <img id="right" alt="" draggable="false">
        <img id="left" alt="" draggable="false">
        <span id="leftTag" class="tag"></span><span id="rightTag" class="tag"></span>
        <div id="rule" aria-hidden="true">
          <svg viewBox="0 0 44 44" fill="none">
            <circle cx="22" cy="22" r="21" fill="#211c16" fill-opacity=".85" stroke="#fff5df" stroke-width="2"/>
            <path d="m17 16-6 6 6 6m10-12 6 6-6 6" stroke="#fff5df" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/>
          </svg>
        </div>
        <input id="split" aria-label="左右拖动分隔线" type="range" min="0" max="100" step="0.1" value="50">
        <p id="error" role="alert" hidden>截图无法打开，请检查图集与 PNG 文件的相对位置。</p>
      </div>
      <figcaption>
        <div class="tools">
          <div class="frame-actions" id="cuts">
            <button>只看左图</button><button>对半看</button><button>只看右图</button>
          </div>
          <div class="source">
            <span>1280 × 720</span>
            <a id="leftLink" target="_blank" rel="noopener">左侧原图 ↗</a>
            <a id="rightLink" target="_blank" rel="noopener">右侧原图 ↗</a>
          </div>
        </div>
        <div class="caption" aria-live="polite"><strong id="scene"></strong><span id="caption"></span></div>
      </figcaption>
    </figure>
  </div>
  <div class="notes">
    <p><b>上版</b>为第六阶段原始画面。第七阶段的<b>实时游览</b>采用原生分辨率和 MSAA 抗锯齿，
      <b>拍照模式</b>用 DXR 对每个光照像素累积 128 次采样，光照缓冲区宽高各为画面的一半。</p>
    <p>直道日落另以 <b>3840 × 2160</b> 单独导出。<a href="__ORIGINAL__" download="track-4k.png">下载 4K 原图 ↓</a></p>
  </div>
  <div class="instructions">
    <div class="keys"><strong>本页</strong><span>拖动画面或按 <kbd>←</kbd> <kbd>→</kbd> 移动分隔线</span>
      <span><kbd>1</kbd> – <kbd>3</kbd> 切换机位</span><span><kbd>C</kbd> 切换对照</span></div>
    <div class="keys"><strong>查看器</strong><span><kbd>P</kbd> 进入或退出拍照</span>
      <span><kbd>M</kbd> 下一个近景</span><span><kbd>0</kbd> 天气</span><span><kbd>T</kbd> 时段</span>
      <span><kbd>F1</kbd> 设置</span><span><kbd>F11</kbd> 导出</span></div>
  </div>
</main>
<script>
const views=__VIEWS__;
const pairs=[['before','tour'],['tour','photo'],['before','photo']];
const labels={before:'上版 · 第六阶段',tour:'实时游览',photo:'DXR 拍照'};
const get=id=>document.getElementById(id), split=get('split'), frame=get('frame');
let active=0, pair=2;
function press(id,chosen){
  Array.from(get(id).children).forEach((b,i)=>b.setAttribute('aria-pressed',String(i===chosen)));
}
function cut(percent){
  split.value=percent;
  const v=Number(split.value);
  frame.style.setProperty('--cut',v+'%');
  get('rule').hidden=v===0||v===100;
  const width=frame.clientWidth, margin=width<550?128:175;
  get('leftTag').hidden=v*width/100<margin && v<50;
  get('rightTag').hidden=(100-v)*width/100<margin && v>50;
  press('cuts',[100,50,0].indexOf(v));
  split.setAttribute('aria-valuetext',labels[pairs[pair][0]]+'占左侧 '+Math.round(v)+'%');
}
function show(i,j){
  active=i;
  pair=j;
  const view=views[i];
  press('views',i);
  press('pairs',j);
  get('error').hidden=true;
  get('scene').textContent=view.title+' · '+view.light;
  get('caption').textContent=view.caption;
  for(const [index,side] of ['left','right'].entries()){
    const mode=pairs[j][index], src=view.files[mode], label=labels[mode];
    const image=get(side), link=get(side+'Link');
    image.onerror=()=>{get('error').hidden=false};
    image.alt=view.title+' · '+view.light+' · '+label;
    image.src=src;
    link.href=src;
    link.setAttribute('aria-label','打开'+image.alt+'原图');
    get(side+'Tag').textContent=label;
  }
  cut(split.value);
}
views.forEach((view,i)=>{
  const button=document.createElement('button');
  button.innerHTML='<span class="preview"><img alt=""><span class="number">0'+(i+1)+'</span></span>'+
    '<span class="card-line">'+view.title+'<small>'+view.light+'</small></span>';
  button.querySelector('img').src=view.files.photo;
  button.onclick=()=>show(i,pair);
  get('views').append(button);
});
Array.from(get('pairs').children).forEach((b,i)=>b.onclick=()=>show(active,i));
Array.from(get('cuts').children).forEach((b,i)=>b.onclick=()=>cut([100,50,0][i]));
function drag(e){
  const rect=frame.getBoundingClientRect();
  cut(100*(e.clientX-rect.left)/rect.width);
}
split.oninput=()=>cut(split.value);
split.onpointerdown=e=>{
  if(!e.isPrimary||e.button!==0)return;
  e.preventDefault();
  split.focus({preventScroll:true});
  split.setPointerCapture(e.pointerId);
  drag(e);
};
split.onpointermove=e=>{if(split.hasPointerCapture(e.pointerId))drag(e)};
window.addEventListener('keydown',e=>{
  if(e.metaKey||e.altKey||e.ctrlKey)return;
  if(/^[1-3]$/.test(e.key))show(Number(e.key)-1,pair);
  else if(e.key.toLowerCase()==='c')show(active,(pair+1)%pairs.length);
  else if(e.key==='ArrowLeft'||e.key==='ArrowRight'){
    cut(Number(split.value)+(e.key==='ArrowLeft'?-1:1)*(e.shiftKey?10:2));
  }else return;
  e.preventDefault();
});
window.addEventListener('resize',()=>cut(split.value));
show(active,pair);
</script>
</body>
</html>
"""


if __name__ == "__main__":
    parser = ArgumentParser(description="用三组同机位截图和单独的 4K 原图生成札幌离线图集。")
    parser.add_argument("captures", type=Path, help="含 10 张 PNG 的截图目录")
    parser.add_argument("output", type=Path, help="输出 HTML 文件路径")
    args = parser.parse_args()
    try:
        build(args.captures, args.output)
    except (OSError, ValueError) as error:
        parser.error(str(error))
    print(f"已生成图集 {args.output}")
