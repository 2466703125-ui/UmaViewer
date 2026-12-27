"""Regenerate a local, dependency-free Kawasaki Player review.

python Tools/KawasakiReview.py D:/Projects/赛马娘/Kawasaki-QA --motion RunA \
    --peer RunB --photos ViewsA --pair BeforeAfterA --perf PerfA --selector SwitchA

All CSV and log summaries are embedded. Full-resolution images and original
records stay in their source folders, linked relative to the output HTML.
"""
from argparse import ArgumentParser
from collections import defaultdict
import csv
from filecmp import cmp
import json
import math
import os
from pathlib import Path
import re
import struct
from urllib.parse import quote


def rows(path):
    if path.exists():
        with path.open(encoding="utf-8-sig", newline="") as stream:
            for record in csv.DictReader(stream, strict=True):
                if None in record or None in record.values():
                    raise ValueError(f"{path.name} contains a partial record")
                yield record


def truth(value):
    return value.lower() == "true"


def group(records, col="run"):
    result = defaultdict(list)
    for row in records:
        result[row[col]].append(row)
    return result


def packed(obj):
    return json.dumps(obj, ensure_ascii=False, allow_nan=False, separators=(",", ":")).replace("<", "\\u003c")


def tag_folder(qa, tag):
    if not tag or tag in (".", "..") or Path(tag).name != tag:
        raise ValueError(f"标签应为单个目录名，收到 {tag!r}")
    folder = qa / tag
    if not folder.is_dir():
        raise FileNotFoundError(folder)
    return folder


def route_data(folder):
    results = []
    summary = {r["run"]: r for r in rows(folder / "routes.csv")}
    for lap, filename in [(True, "avatar.csv"), (False, "travel.csv")]:
        for name, frames in group(rows(folder / filename)).items():
            report = summary.get(name, {})
            points, flags = [], [0] * 4
            first_bad, invalid, distance, dirt, peak = None, 0, 0, 0, 0
            last_cover = None
            interval = max(1, math.ceil(len(frames) / 580))
            for i, r in enumerate(frames):
                if lap:
                    x, y, z = (float(r[c]) for c in ("u", "height", "n"))
                    distance = float(r["distance"])
                    speed = float(r["speed"])
                    dirt += float(r["mud"]) > .99
                    mask = sum(1 << b for b, c in enumerate(("clear", "supported", "headClear", "viewClear"))
                               if not truth(r[c]))
                else:
                    x, y, z = (float(r[c]) for c in "xyz")
                    distance += float(r["step"])
                    speed = float(r["step"]) * 60
                    mask = int(r["mask"])
                peak = max(peak, speed)
                covered = truth(r.get("covered", "False"))
                for b in range(4):
                    flags[b] += bool(mask & (1 << b))
                if mask:
                    invalid += 1
                    if first_bad is None:
                        first_bad = i
                if (i % interval == 0 or i == len(frames) - 1 or i == first_bad or covered != last_cover
                        or points and abs(y - points[-1][2]) > .12):
                    points.append([round(x, 3), round(z, 3), round(y, 3), round(distance, 3),
                                   int(r["frame"]), round(speed * 3.6, 2), mask, int(covered)])
                last_cover = covered
            passed = (truth(report.get("passed", "False")) and not invalid and
                      len(frames) == int(report["samples"]) and report["legs"] == report["planned"])
            results.append(dict(name=name, lap=lap, passed=passed, points=points, flags=flags,
                                samples=len(frames), invalid=invalid, distance=round(distance, 2),
                                gap=float(report["gap"]) if report else None,
                                rise=float(report["rise"]) if report else None,
                                legs=report.get("legs", "?") + "/" + report.get("planned", "?"),
                                speed=round(peak * 3.6, 1), weather=int(frames[0]["weather"]),
                                covered=sum(truth(r.get("covered", "False")) for r in frames),
                                dirt=dirt, coat=frames[-1].get("coatMud")))
    return results


def bench(folder):
    result = []
    for spot, data in group(rows(folder / "milliseconds.csv"), "spot").items():
        times = [float(r["ms"]) for r in data]
        if any(not math.isfinite(x) or x <= 0 for x in times):
            raise ValueError("窗口帧时必须为正值")
        ordered = sorted(times)
        tail = ordered[-math.ceil(len(times) * .01):]
        result.append(dict(spot=int(spot), frames=len(times), seconds=round(sum(times) / 1000, 2),
                           avg=round(1000 * len(times) / sum(times), 2),
                           p99=round(ordered[math.ceil(len(times) * .99) - 1], 2),
                           low=round(1000 * len(tail) / sum(tail), 2),
                           line=[round(t, 2) for t in times]))
    return result


def contacts(folder, rail_folder):
    stations = list(rows(folder / "contact.csv"))
    shapes = list(rows(folder / "geometry.csv"))
    jumps = list(rows(rail_folder / "jumps.csv"))
    stops = list(rows(folder / "stops.csv"))
    clearance = [float(r["crossingClearance"]) for r in jumps]
    counts = [0] * 6
    for sample in rows(rail_folder / "flight.csv"):
        for bit in range(6):
            counts[bit] += bool(int(sample["mask"]) & 1 << bit)
    return dict(
        contacts=len(stations), geometry=len(shapes), stops=len(stops), jumps=len(jumps),
        invalidContacts=sum(int(s["invalid"]) != 0 or abs(float(s["gapError"])) >= .045 or
                            float(s["drift"]) >= .025 for s in stations),
        invalidGeometry=sum(int(s["invalid"]) != 0 or abs(float(s["gapError"])) >= .045 or
                            not truth(s["hit"]) for s in shapes),
        invalidStops=sum(int(s["mask"]) != 0 or float(s["gap"]) >= .28 for s in stops),
        invalidJumps=sum(not truth(s["passed"]) for s in jumps),
        error=max((abs(float(s["gapError"])) * 1000 for s in stations), default=None),
        clearance=min(clearance, default=None), flightIssues=counts, jumpRows=jumps, stationRows=stations,
        labels={int(s["index"]): s["name"] for s in stops}
    )


def photo_size(path):
    with path.open("rb") as stream:
        header = stream.read(24)
    if header[:8] != b"\x89PNG\r\n\x1a\n":
        raise ValueError(f"无法读取截图 {path}")
    return struct.unpack(">II", header[16:])


def logs(folder, href):
    reports = []
    for suffix in ("-11.log", "-12.log", ".log"):
        path = folder.with_name(folder.name + suffix)
        if not path.is_file():
            continue
        text = path.read_text(encoding="utf-8-sig", errors="replace")
        result = re.findall(r"\[KawasakiQA\] Finish faults=(\d+)", text)
        gpu = re.search(r"\[KawasakiQA\] (?:OK|FAIL) (\d+x\d+ \S+ .+)", text)
        settings = re.search(r"\[KawasakiBench\] window=([^\n]+?) GPU=", text)
        flags = re.findall(r"\[KawasakiQA\] FAIL (.+)", text)
        actor = re.search(r"\[KawasakiRun\] model=(\S+) scale=(\S+) radius=(\S+)", text)
        weather = re.findall(r"\[KawasakiQA\] OK in-place panel weather (\d+)", text)
        switches = re.findall(r"\[KawasakiQA\] OK track panel (\d+) and old walker released", text)
        gates = re.findall(r"\[KawasakiQA\] OK gate (\d+) start (\d+)m", text)
        reports.append(dict(tag=folder.name, path=href(path), file=path.name,
                            actor=list(actor.groups()) if actor else [], weather=weather,
                            switches=switches, gates=gates, toggled="OK F8 stock course" in text and "OK F8 enhancement" in text,
                            reattached="OK animated runner reattached" in text,
                            faults=int(result[-1]) if result else None, flags=flags,
                            device=gpu[1].strip() if gpu else "",
                            settings=settings[1].strip() if settings else ""))
    return reports


def comparisons(folder, href):
    """Match actual camera poses, never line up arbitrary images by index."""
    views = {r["name"]: r for r in rows(folder / "views.csv")}
    for name, a in views.items():
        if not name.startswith("enhanced-"):
            continue
        base = name[len("enhanced-"):]
        b = views.get("stock-" + base)
        first, second = folder / (name + ".png"), folder / ("stock-" + base + ".png")
        if not (b and first.is_file() and second.is_file()):
            continue
        if (any(abs(float(a[c]) - float(b[c])) > .002 for c in ("x","y","z","yaw","pitch","fov"))
                or a["weather"] != b["weather"] or a["period"] != b["period"]
                or photo_size(first) != photo_size(second)):
            continue
        yield dict(name=base, before=href(second), after=href(first))


def build(args):
    qa = Path(os.path.abspath(args.root)).resolve()
    dest = (qa / args.out).resolve()
    if dest.suffix.lower() != ".html" or dest.parent != qa:
        raise ValueError("--out 须为 QA 目录下的 HTML 文件名")

    def href(path):
        return quote(Path(os.path.relpath(path, dest.parent)).as_posix(), safe="/-._~")

    motion = tag_folder(qa, args.motion)
    photos = [tag_folder(qa, name) for name in args.photos or []]
    perf = tag_folder(qa, args.perf) if args.perf else None
    pair = tag_folder(qa, args.pair) if args.pair else None
    selector = tag_folder(qa, args.selector) if args.selector else None
    rails = tag_folder(qa, args.rails) if args.rails else motion
    peer = tag_folder(qa, args.peer) if args.peer else None
    sources = list(dict.fromkeys(f for f in [motion, *photos, pair, rails, perf, selector, peer] if f))
    comparisons_by_file = {}
    if peer is not None:
        if peer.samefile(motion):
            raise ValueError("请分别指定两次独立实跑")
        for name in ("avatar", "travel", "routes", "stops", "contact", "geometry", "jumps", "flight", "inputs"):
            a, b = [folder / (name + ".csv") for folder in (motion, peer)]
            comparisons_by_file[a.name] = a.is_file() and b.is_file() and cmp(a, b, shallow=False)
    routes = route_data(motion)
    reviews = {f.name: logs(f, href) for f in sources}
    checks = contacts(motion, rails)
    # The check exporter records English stop names. Only map a newer
    # translated name when the actual stop and the project still agree.
    site = Path(__file__).resolve().parents[1] / "Assets" / "Resources" / "KawasakiSite.json"
    if site.is_file():
        places = json.loads(site.read_text(encoding="utf-8-sig"))["places"]
        for record in rows(motion / "stops.csv"):
            index = int(record["index"])
            if 0 <= index < len(places):
                p = places[index]
                if (record["name"] == p["en"] and
                        all(abs(p[key] - float(record[key])) < .28 for key in "xyz")):
                    checks["labels"][index] = p["zh"]
    pictures, files, cameras_seen = [], [], set()
    for folder in sources:
        for path in sorted(folder.glob("*.csv")):
            files.append([href(path), folder.name + "/" + path.name])
        if folder not in [*photos, motion, rails]:
            continue
        cameras = {r["name"]:r for r in rows(folder / "views.csv")}
        for path in sorted(folder.glob("*.png")):
            name = path.stem
            camera = cameras.get(name, {})
            if camera:
                pose = tuple(sorted(camera.items()))
                if pose in cameras_seen:
                    continue
                cameras_seen.add(pose)
            stop = re.fullmatch(r"stop-(\d+)", name)
            station = checks["labels"].get(int(stop[1]), "") if stop else ""
            family = ("天气与时段" if name.startswith("weather-") else "场景机位" if camera else "快捷地点" if stop else
                      "护栏与碰撞" if name.startswith(("flight-","rail-","contact-")) else "角色实跑")
            pictures.append(dict(name=name, station=station, family=family, path=href(path),
                                 tag=folder.name, size=" × ".join(map(str,photo_size(path))),
                                 weather=camera.get("weather"), time=camera.get("period")))

    for path in sorted((motion / "plan").glob("*")):
        if path.is_file() and path.suffix in (".csv", ".json"):
            files.append([href(path), motion.name + "/plan/" + path.name])
    for name in args.audit or ():
        path = qa / name
        if path.parent != qa or not path.is_file() or path.suffix != ".json":
            raise ValueError("请传入本次复核的 JSON 文件名")
        files.append([href(path), path.name])
    data = dict(routes=routes, checks=checks, photos=pictures, files=files, peer=args.peer,
                parity=comparisons_by_file,
                logs=reviews, motion=motion.name, selector=selector.name if selector else None,
                perf=bench(perf) if perf else [], pairs=list(comparisons(pair, href)) if pair else [])
    page = TEMPLATE.replace("__KAWASAKI_DATA__", packed(data))
    dest.write_text(page, encoding="utf-8")
    print(f"{dest}  |  {len(routes)} 条路径，{len(pictures)} 张截图，{len(data['pairs'])} 组对照")


def main():
    parser = ArgumentParser(description="汇总川崎竞马场本地 Player 实测资料")
    parser.add_argument("root", type=Path, help="Kawasaki-QA 目录")
    parser.add_argument("--motion", required=True, help="完整实跑标签")
    parser.add_argument("--photos", nargs="+", help="额外截图标签，可指定多个")
    parser.add_argument("--peer", help="另一图形接口上的完整实跑标签")
    parser.add_argument("--audit", nargs="+", help="本次独立复核的 JSON 文件名")
    parser.add_argument("--pair", help="原生与增强层同机位标签")
    parser.add_argument("--perf", help="正常窗口帧时标签")
    parser.add_argument("--selector", help="切场、赛程与天气回归标签")
    parser.add_argument("--rails", help="单独的跳栏标签，默认取实跑标签")
    parser.add_argument("--out", default="川崎竞马场-实跑验收.html")
    build(parser.parse_args())

TEMPLATE = r"""<!doctype html>
<html lang="zh-CN">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<meta name="color-scheme" content="light">
<title>川崎竞马场 · 角色实跑与场景验收</title>
<style>
*{box-sizing:border-box}html{scroll-behavior:smooth;scroll-padding-top:75px}
:root{--ink:#102e50;--blue:#085beb;--mid:#496682;--line:#dbe6f0;--light:#edf5fe;--cyan:#26ccff;--muted:#63809b}
body{margin:0;background:#f4f8fc;color:var(--ink);font:15px/1.6 "Segoe UI","Microsoft YaHei",sans-serif;font-variant-numeric:tabular-nums}
a{color:var(--blue);text-decoration:none}a:hover{text-decoration:underline}
button,input,select{font:inherit;color:inherit;cursor:pointer}button{border:0;background:none;padding:0}
button:focus-visible,a:focus-visible,input:focus-visible,select:focus-visible{outline:3px solid #ffbd42;outline-offset:3px}
img{display:block;width:100%;height:auto}h1,h2,h3,p{margin:0}h2{font-size:26px;letter-spacing:-.5px}h3{font-size:17px}
.wrap{width:min(1210px,92%);margin:auto}nav{position:sticky;top:0;z-index:9;background:#ffffffed;backdrop-filter:blur(18px);border-bottom:1px solid var(--line)}
nav .wrap,.row,.tags,.buttons,.meta{display:flex;align-items:center;gap:12px}
nav .wrap{height:60px;justify-content:space-between;white-space:nowrap}
.logo{display:flex;align-items:center;gap:10px;color:var(--ink);font-size:16px;font-weight:750;letter-spacing:.7px}
.logo svg{width:47px;height:29px}.navlinks{display:flex;gap:26px;overflow-x:auto}.navlinks a{font-size:14px;color:var(--mid)}
header{position:relative;isolation:isolate;overflow:hidden;background:radial-gradient(ellipse at 74% 75%,#1f96ec,#093973 80%);color:white}
#cover{position:absolute;inset:0;width:100%;height:100%;object-fit:cover;object-position:center 48%;z-index:-2}
header:after{content:"";position:absolute;inset:0;background:linear-gradient(90deg,#012a59f5 0%,#053e80c7 32%,#124c7208 81%),linear-gradient(0deg,#0c326977,#07264500 50%);z-index:-1}
header .wrap{position:relative;padding:64px 0 88px}h1{font-size:clamp(40px,6vw,76px);line-height:1.2;font-weight:750;letter-spacing:1px;margin:12px 0 7px}
header p{font-size:19px;color:#e9f6ff;letter-spacing:2px;font-weight:450}
.eyebrow{font-size:12px;letter-spacing:3px;font-weight:700;color:#bde8ff}
#heroMeta{color:#cceaff;font-size:13px;margin-top:18px}
#heroOpen{position:absolute;bottom:72px;right:0;border-radius:9px;padding:7px 12px;color:white;border:1px solid #ffffff62;background:#04285170;font-size:13px}
.stats{display:grid;grid-template-columns:repeat(4,1fr);padding:21px 3px;margin-top:-45px;position:relative}
.box{border-radius:16px;background:white;border:1px solid var(--line);box-shadow:0 5px 17px #183c7106}
.stat{padding:3px 24px;border-left:1px solid var(--line)}.stat:first-child{border-left:0}
.stat b{display:block;font-size:31px;line-height:1.4;color:#073e84;font-weight:650;letter-spacing:-.7px}.stat small{font-size:14px;letter-spacing:0;font-weight:500}
.stat span,.sub,figcaption,.hint,.unit,.meta{font-size:13px;color:var(--mid)}.sub,.hint{line-height:1.75}.hint{padding:12px 0 0}
section{margin-top:42px}.section-heading{display:flex;justify-content:space-between;align-items:center;gap:12px;margin-bottom:14px}
.label{font-size:11px;font-weight:650;letter-spacing:2px;color:#146de6;text-transform:uppercase;display:block}
.group{display:grid;grid-template-columns:minmax(0,1.8fr) minmax(295px,1fr);gap:18px;align-items:stretch}
.mapBox{padding:20px;display:flex;flex-direction:column;min-width:0}
.mapBox .row{justify-content:space-between;flex-wrap:wrap}.summary{padding:22px}
select{background:white;border:1px solid #c8dcf0;border-radius:9px;padding:8px 12px;max-width:100%;font-size:14px}
#routeSelect{min-width:165px}.buttons{flex-wrap:wrap;gap:8px}
.control,.buttons button{font-size:13px;line-height:24px;font-weight:550;padding:5px 13px;color:#235078;background:var(--light);border-radius:7px}
.buttons button.active,.control.active{background:var(--blue);color:white}.control:hover,.buttons button:hover{filter:brightness(.94)}
#map{overflow:hidden;margin:14px 0 10px;position:relative;display:flex;align-items:center;border:1px solid #e3ecf6;border-radius:12px;min-height:230px;flex-grow:1;
background-color:#f8fbff;background-image:radial-gradient(#b8ddfa 1px,transparent 1.2px);background-size:19px 19px}
#map svg{width:100%;aspect-ratio:2.2}#map svg path{fill:none;stroke-linecap:round;stroke-linejoin:round}
#where{font:12px/1.6 Consolas,monospace;color:#4c6c87;position:absolute;bottom:4px;right:10px}
#elev svg{width:100%;display:block}#elev{margin-bottom:6px}#elev .row{font-size:12px;color:var(--mid)}#step{width:100%;accent-color:var(--blue);margin:6px 0}#sample{font-size:13px;color:var(--mid);min-height:20px}
.legend{display:flex;flex-wrap:wrap;gap:13px;font-size:12px;color:#4b6d86}
.legend i{height:8px;width:8px;margin-right:5px;border-radius:100%;display:inline-block;background:var(--blue)}
.legend i.green{background:#00a78c}.legend i.bad{background:#ef7956}
.badge{font-size:12px;line-height:1.5;color:#08745e;background:#e1f7ef;display:inline-flex;border-radius:16px;padding:4px 10px;align-items:center;white-space:nowrap;font-weight:650}
.badge.issue{color:#ad4218;background:#fff0e8}.badge.idle{color:#456883;background:#ecf3fa}
.spread{justify-content:space-between}.metric{font-size:33px;color:#093e82;line-height:1.5;font-weight:650}
.details{display:grid;grid-template-columns:repeat(2,1fr);gap:14px 24px;margin:18px 0}
.details>div{border-top:1px solid var(--line);padding-top:9px}.details b{display:block;font-size:18px;font-weight:600}
.mask{background:#f3f8ff;padding:12px;border-radius:9px;font-size:13px}
.tbl{overflow:auto;margin-top:15px}table{width:100%;border-collapse:collapse;text-align:right;font-size:14px;white-space:nowrap}
#routeTable{max-height:405px;scrollbar-color:#c7dcee white}
#routeTable th{position:sticky;top:0}
#routePics{display:flex;gap:12px;margin-top:12px;overflow-x:auto}
#routePics button{min-width:min(42%,245px);width:245px;flex:0 0 auto}
#routePics img{border-radius:9px;aspect-ratio:16/9;object-fit:cover}
#routePics span{display:block;margin-top:6px}
#pages{display:flex;align-items:center;justify-content:center;gap:18px;margin-top:18px}
#pages button:disabled{opacity:.4;cursor:default}
td,th{padding:12px 17px;border-bottom:1px solid #e7eff7}th{font-size:13px;font-weight:500;background:#f8fbff;color:var(--mid)}
th:first-child,td:first-child{text-align:left}tbody tr:last-child td{border:0}tbody tr.selected td{background:#ebf5ff}table button{color:var(--blue);font-weight:600}
.grid4,.grid2,.gallery{display:grid;gap:15px;grid-template-columns:repeat(4,minmax(0,1fr))}
.grid2{grid-template-columns:repeat(2,minmax(0,1fr))}.gallery{grid-template-columns:repeat(3,minmax(0,1fr));margin-top:15px}
.panel{padding:18px 20px}.panel .metric{font-size:26px}.panel .sub{margin-top:8px}
.compare{background:#071f36;overflow:hidden;position:relative;aspect-ratio:16/9;border-radius:12px;margin:14px 0}
.compare img{position:absolute;inset:0;height:100%;object-fit:contain;pointer-events:none}
#new{clip-path:inset(0 0 0 var(--split))}.compare .cut{position:absolute;top:0;bottom:0;left:var(--split);background:white;width:2px;pointer-events:none}
.cut:after{content:"↔";position:absolute;top:50%;left:1px;transform:translate(-50%,-50%);width:42px;height:42px;line-height:39px;font-size:25px;text-align:center;border-radius:50%;color:#0b61d1;background:white;box-shadow:0 0 0 4px #ffffff50}
.compare input{position:absolute;inset:0;width:100%;height:100%;margin:0;opacity:0;cursor:ew-resize}
.compare:focus-within{outline:3px solid #ffbd42;outline-offset:3px}
.tag{position:absolute;top:13px;background:#002449aa;color:white;font-size:13px;border-radius:7px;padding:4px 11px}
.tag.left{left:13px}.tag.right{right:13px;background:#0355d5cd}
.photo{border-radius:12px;overflow:hidden;min-width:0;text-align:left;display:block}
.photo div{overflow:hidden;position:relative;background:#e6f2ff;aspect-ratio:16/9}
.photo img{transition:transform .22s ease-in-out}.photo:hover img{transform:scale(1.035)}
.photo b,.photo small{display:block;white-space:nowrap;text-overflow:ellipsis;overflow:hidden;margin:10px 14px 0}
.photo small{font-size:12px;margin:1px 14px 12px;color:var(--mid)}
dialog{width:100%;height:100%;max-width:none;max-height:none;padding:0;background:#041325ef;color:white;border:0}
dialog[open]{display:grid;grid-template-rows:auto 1fr auto;gap:10px;padding:15px 22px}
dialog::backdrop{background:#00152e}#full{width:100%;height:100%;object-fit:contain;min-height:0}
dialog a{color:#99d5ff}dialog .control{background:#ffffff1e;color:white}#caption{color:#d8ecff;text-align:center}
dialog h3{max-width:70%;white-space:nowrap;text-overflow:ellipsis;overflow:hidden}
.spark{width:100%;height:76px;display:block;background:linear-gradient(0deg,#ecf6ff,white);margin:12px 0}
.audit{display:flex;gap:13px;align-items:center;justify-content:space-between;padding:11px 0;border-bottom:1px solid var(--line);font-size:14px}
.audit a{overflow-wrap:anywhere}.audit:last-child{border:0}details{margin:15px 0}summary{cursor:pointer;color:var(--blue)}
.links{display:flex;flex-wrap:wrap;gap:8px 18px;padding-top:12px;font-size:13px}
footer{padding:28px 0 40px;color:var(--muted);font-size:13px;text-align:center}
[hidden]{display:none!important}
@media(max-width:950px){.group{grid-template-columns:1fr}.grid4{grid-template-columns:repeat(2,minmax(0,1fr))}.gallery{grid-template-columns:repeat(2,minmax(0,1fr))}.stat{padding:0 14px}.stat b{font-size:26px}}
@media(max-width:680px){.wrap{width:93%}nav .wrap{height:48px}.logo{font-size:0;gap:0}.logo svg{width:38px}.navlinks{gap:16px;scrollbar-width:none}.navlinks::-webkit-scrollbar{display:none}.navlinks a{font-size:13px}.grid2,.gallery{grid-template-columns:1fr}.stats{grid-template-columns:1fr 1fr;row-gap:16px;padding:14px 3px}.stat:nth-child(3){border:0}.stat b{font-size:25px}header .wrap{padding:48px 4px 80px}#heroMeta{max-width:78%;font-size:11px}header p{font-size:15px}#heroOpen{bottom:58px;font-size:12px}section{margin-top:30px}h2{font-size:22px}.section-heading{flex-wrap:wrap}.panel,.mapBox,.summary{padding:14px}.grid4{gap:10px}.grid4 h3{font-size:15px}.grid4 .badge{font-size:11px}.grid4 .row,.panel .row{flex-wrap:wrap}.compare{margin:10px 0}.tag{font-size:11px;top:7px}.tag.left{left:7px}.tag.right{right:7px}.cut:after{width:30px;height:30px;font-size:19px;line-height:27px}.audit{flex-wrap:wrap}.audit .sub{display:none}.hint{font-size:12px}#map{min-height:190px}.legend{gap:8px}.details{gap:10px}dialog[open]{padding:12px 8px}}
@media(prefers-reduced-motion:reduce){html{scroll-behavior:auto}.photo img{transition:none}}
</style>
</head>
<body>
<nav><div class="wrap">
<a class="logo" href="#top"><svg viewBox="0 0 50 30" fill="none" stroke-width="3.6"><rect x="3" y="3" rx="12" width="44" height="24" stroke="#1474ee"/><rect x="10" y="10" width="30" height="10" rx="5" stroke="#4ec3f8"/><path stroke="#0043a5" d="M26 1v11"/></svg>川崎 · 10103</a>
<div class="navlinks"><a href="#run">实跑轨迹</a><a href="#collision">碰撞检查</a><a href="#pair">同机位对照</a><a href="#gallery">场景图集</a><a href="#perf">帧时</a><a href="#source">原始记录</a></div>
</div></nav>
<header id="top"><img id="cover" alt="" hidden><div class="wrap">
<div class="eyebrow">KAWASAKI RACECOURSE　 /　10103</div>
<h1>川崎竞马场</h1><p>角色实跑与场景验收</p><div id="heroMeta"></div>
<button id="heroOpen" hidden>查看原图　↗</button></div></header>
<main class="wrap">
<div class="stats box" id="stats"></div>
<div id="issues" hidden class="hint"></div>
<section id="run"><div class="section-heading">
<div><span class="label">Motion</span><h2>实跑轨迹</h2></div>
<div id="runStatus"></div></div>
<div class="group">
<div class="box mapBox">
<div class="row"><select aria-label="选择实跑路线" id="routeSelect"></select>
<div class="legend"><span><i></i>实测轨迹</span><span><i class="green"></i>起点</span><span><i class="bad"></i>异常样本</span></div></div>
<div id="map"><svg viewBox="0 0 704 320" role="img" aria-label="角色 XZ 平面位移"></svg><span id="where"></span></div>
<div id="elev" hidden><div class="row"><b>脚底标高</b><span>深蓝色表示头部有遮蔽</span></div><svg viewBox="0 0 704 94" role="img" aria-label="随里程变化的标高"></svg></div>
<input type="range" id="step" min="0" value="0" aria-label="查看途中位置"><div id="sample"></div>
</div>
<div class="box summary" id="routeInfo"></div>
</div>
<div id="routePics"></div>
<div class="tbl box" id="routeTable"></div>
<p class="hint">测试调用原角色控制器，按 60 Hz 推进。整圈采样含静止起点，往返路线从迈出第一步开始记录。轨迹按世界 XZ 坐标等比绘制，滑块展示抽样点。每条去程和回程单独起跑，重复路段的里程分别累计。</p>
</section>
<section id="collision"><div class="section-heading">
<div><span class="label">Contact &amp; clearance</span><h2>碰撞与越栏</h2></div></div>
<div class="grid4" id="counts"></div><div id="flight"></div>
<div class="box panel" id="selector" style="margin-top:15px" hidden></div></section>
<section id="pair"><div class="section-heading">
<div><span class="label">Before &amp; after</span><h2>同机位对照</h2></div><select id="angles" aria-label="选择对照机位"></select></div>
<div class="box panel"><div class="compare" style="--split:50%">
<img id="old" alt="原场景"><img id="new" alt="川崎重建"><span class="tag left">原场景</span><span class="tag right">川崎重建</span><span class="cut"></span>
<input aria-label="调整原场景与重建场景的分界" type="range" min="0" max="100" value="50" id="split">
</div><div class="row spread"><span class="sub">拖动分界线查看细节。原场未建模的位置可能看到空白或建筑背面。</span><div class="buttons"><button id="openOld">原场大图</button><button id="openNew">重建大图</button></div></div></div>
</section>
<section id="gallery"><div class="section-heading"><div><span class="label">Player captures</span><h2>场景图集</h2></div><div id="countPics" class="sub"></div></div>
<div class="buttons" id="tabs"></div><div class="gallery" id="photos"></div>
<div id="pages" hidden><button class="control" id="pagePrev">上一页</button><span class="sub" id="pageLabel"></span><button class="control" id="pageNext">下一页</button></div></section>
<section id="perf"><div class="section-heading"><div><span class="label">Frame time</span><h2>窗口帧时</h2></div><span id="quality" class="sub"></span></div>
<div id="times" class="grid2"></div>
<p class="hint">每个机位预热 120 帧后计时。平均 FPS 按帧数除以总秒数计算。P99 取帧时升序排列后第 99 百分位向上取整的样本。1% Low 为最慢 1% 帧的平均帧时换算成的 FPS。</p></section>
<section id="source"><div class="section-heading"><div><span class="label">Evidence</span><h2>原始记录</h2></div></div>
<div class="panel box"><div id="reports"></div>
<details><summary>查看测线、角色轨迹、碰撞、帧时与独立复核记录</summary><div class="links" id="csv"></div></details>
<p class="hint">本页仅汇总列出标签的本机 Player 记录。检测范围限于已走路线、体型、天气和取景位置。点击截图可查看原图，左右键切换，Esc 关闭。离线浏览时请保留同目录下的标签文件夹和日志。</p>
</div></section></main>
<footer>川崎竞马场　·　UmaViewer　/　10103<br>
地理参考　<a href="https://www.openstreetmap.org/copyright">© OpenStreetMap contributors · ODbL</a>　国土地理院　国土交通省 Project PLATEAU
</footer>
<dialog id="zoom"><div class="row spread"><h3 id="pictureName"></h3><button class="control" id="closeZoom">关闭　×</button></div>
<img id="full" alt=""><div class="row spread"><button class="control" id="prev">上一张</button><span id="caption"></span>
<a id="original" href="#" target="_blank" rel="noopener">原图 ↗</a><button class="control" id="next">下一张</button></div></dialog>
<script type="application/json" id="records">__KAWASAKI_DATA__</script>
<script>
'use strict';
const $=id=>document.getElementById(id),d=JSON.parse($('records').textContent);
const esc=t=>String(t??'').replace(/[&<>"']/g,c=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const num=(n,k=0)=>Number.isFinite(n)?n.toLocaleString('zh-CN',{maximumFractionDigits:k,minimumFractionDigits:k}):'—';
const badge=(t,mode='')=>'<span class="badge '+mode+'">'+esc(t)+'</span>';
const sum=(xs,f)=>xs.reduce((s,r)=>s+f(r),0);
const weather=['晴','阴','雨','雪'],times=['清晨','正午','黄昏','夜间'];
const titles={overview:'全场鸟瞰',finish:'终点直道',sand:'砂地纹理',grandstands:'看台全景',aerial:'空中视角',vision:'内场大屏',turn:'弯道',lawn:'内场草坪',
 '0':'终点 · 0°','90':'终点 · 90°','180':'终点 · 180°','270':'终点 · 270°',
 'night-stretch':'夜场直道','rain-finish':'雨中终点','snow-rail':'雪天护栏','night-screen':'夜场大屏','rain-screen':'雨夜大屏',
 stair:'地下入口',subway:'地下连廊','park-exit':'内场出口',inner:'内侧测线','outer-rain':'外侧测线','jog-reverse':'反向小跑',
 'park-apron':'内栏观赛台','park-mesh-bridge':'网桥步道','park-grid':'网桥游具','park-horse':'木马游园区','park-picnic':'烧烤广场',
 'stand1-terrace':'一号看台露台','stand2-terrace':'二号看台露台','stand1-4f':'一号看台四楼','stand2-4f':'二号看台四楼',
 'stand-link':'二楼连廊','stand-paddock':'亮相圈','stand-rosita':'罗西塔广场','stand-kentucky':'肯塔基休息区','stand-food':'餐饮层',
 'stand1-orange':'一号看台橙色座区','stand2-sky':'二号看台临场座区','stand2-S':'二号看台 S 席','stand1-lane':'一号看台走廊',
 'stand1-front':'一号看台立面','stand-twin':'两座看台全景',
 'ceremony':'颁奖区','green-terrace':'亮相圈观赛台','horse-chute':'亮相圈马道','ring-back':'亮相圈后段','main-entrance':'正门通道',
 'infield-avenue':'内场主路','park-lane':'停车区通道','blue-carpet':'蓝毯颁奖区','paddock':'亮相圈','chute':'入场马道','main-gate':'正门',
 'mall':'商业街','infield-hall':'内场广场','parking':'内场停车区','park-lawn':'公园草地','infield-night':'夜场全景','stands-rain':'雨中看台',
 'mall-sign':'商场长招牌','shop-stairs':'二号看台卖店与楼梯','ramp-lawn':'地下道上方草坪','shop-aisle':'二号看台卖店通道',
 'five-hundred':'500 米标牌','marker-side':'500 米标牌侧视','grass-detail':'草叶近景','grass-rain':'雨中草地','grass-snow':'雪中草地','grass-night':'夜间草地',
 'step-art':'地下道阶梯彩绘',route409:'国道 409 号装饰墙','front-street':'场前道路','city-sidewalk':'街区人行道',
 'photo-finish':'终点标志','city-night':'街区夜景','city-tama':'多摩川沿岸','city-minatocho':'港町站周边',
 'passage-west':'地下西段','cross-home':'直道下方','park-side':'内场侧','ramp':'坡道扶手','course':'跑道护栏',
 'grid-1400':'1,400 米起点段','grid-1600':'1,600 米引道','grid-2100':'2,100 米起点段',underpass:'地下通道','above-passage':'通道上方直道',
 home:'看台直道',away:'对面直道',far:'远端弯道',Home:'砂地直道','First turn':'一二弯',Back:'对面直道','Far turn':'三四弯',
 '1600 m':'1,600 米起点',Passage:'地下入口',Concourse:'地下连廊',Exit:'内场出口',Vision:'巨型屏幕'};
function title(name){
 if(titles[name])return titles[name];
 const wx=name.match(/^weather-([0-3])-([0-3])$/);
 if(wx)return times[wx[2]]+' · '+weather[wx[1]]+'天直道';
 const way=name.match(/^(.+)-(out|back)$/);
 if(way)return title(way[1])+(way[2]==='out'?' · 去程':' · 回程');
 const flight=name.match(/^flight-(.+?)-(-?1)$/);
 if(flight)return title(flight[1])+' · 跨栏 '+(flight[2]==='1'?'A':'B');
 const stop=name.match(/^stop-(\d+)$/);
 if(stop)return title(d.checks.labels[Number(stop[1])]||('地点 '+(Number(stop[1])+1)));
 const part=name.match(/^(.+)-(start|end|stuck|\d\d)$/);
 if(part)return title(part[1])+' · '+({start:'起步',end:'抵达',stuck:'受阻'}[part[2]]||part[2]);
 return name;
}
const hide=id=>{$(id).hidden=true;document.querySelector('a[href="#'+id+'"]').hidden=true};
const allReports=Object.values(d.logs).flat(),motionLogs=d.logs[d.motion]||[];
const device=motionLogs.find(r=>r.device)||allReports.find(r=>r.device);
$('heroMeta').textContent=device?device.device.replace('x',' × ').replace(' Direct3D','　·　Direct3D'):'Unity Player　·　10103';
const needsReview=allReports.filter(r=>r.faults!==0);
if(needsReview.length){
 $('issues').innerHTML=badge('有待复核的记录','issue')+'　'+needsReview.map(r=>esc(r.file)).join('、')+'　<a href="#source">查看日志</a>';
 $('issues').hidden=false;
}
const actor=motionLogs.find(r=>r.actor.length)?.actor;
if(actor)$('heroMeta').append(document.createElement('br'),document.createTextNode('模型 '+actor[0]+'　·　体型比例 '+actor[1]+'　·　碰撞半径 '+actor[2]+' m'));
const laps=d.routes.filter(r=>r.lap),links=d.routes.filter(r=>!r.lap),issues=sum(d.routes,r=>r.invalid);
const stat=(label,value,unit)=>'<div class="stat"><span>'+label+'</span><b>'+value+' <small>'+unit+'</small></b></div>';
$('stats').innerHTML=stat('整圈测线',num(laps.length),'条')+stat('单向通行记录',num(links.length),'次')+
 stat('累计水平里程',num(sum(d.routes,r=>r.distance)/1000,2),'km')+
 stat('移动采样步数',num(sum(d.routes,r=>r.samples-(r.lap?1:0))),'步');
function table(head,body){
 return '<table><thead><tr>'+head.map(t=>'<th>'+esc(t)+'</th>').join('')+'</tr></thead><tbody>'+body.join('')+'</tbody></table>';
}
const cell=(label,value)=>'<div><span class="sub">'+esc(label)+'</span><b>'+esc(value)+'</b></div>';
let active=0,chart,elevation;
function showSample(){
 const p=d.routes[active].points[$('step').value];
 const [x,y]=chart(p);
 $('probe').setAttribute('cx',x);$('probe').setAttribute('cy',y);
 $('probe').setAttribute('fill',p[6]?'#ed6339':'#085beb');
 if(elevation){
  const [ex,ey]=elevation(p);
  $('ep').setAttribute('cx',ex);$('ep').setAttribute('cy',ey);
 }
 $('where').textContent='X '+num(p[0],1)+'　Z '+num(p[1],1)+' m';
 $('sample').textContent='采样序号 '+num(p[4])+'　｜　'+num(p[3],1)+' m　｜　'+num(p[5],1)+' km/h　｜　标高 '+num(p[2],2)+' m'+(p[7]?'　·　有遮蔽':'')+(p[6]?'　·　异常掩码 '+p[6]:'');
}
function drawRoute(i){
 active=i;
 $('routeSelect').value=String(i);
 const r=d.routes[i],ps=r.points,X=ps.map(p=>p[0]),Z=ps.map(p=>p[1]);
 const midX=(Math.min(...X)+Math.max(...X))/2,midZ=(Math.min(...Z)+Math.max(...Z))/2;
 const scale=Math.min(620/Math.max(Math.max(...X)-Math.min(...X),2),242/Math.max(Math.max(...Z)-Math.min(...Z),2));
 chart=p=>[+(352+(p[0]-midX)*scale).toFixed(2),+(160-(p[1]-midZ)*scale).toFixed(2)];
 const path=(q,color,w)=>'<path d="M'+q.map(p=>chart(p).join(',')).join('L')+'" stroke="'+color+'" stroke-width="'+w+'"/>';
 const dot=(p,color,size,id='')=>'<circle id="'+id+'" cx="'+chart(p)[0]+'" cy="'+chart(p)[1]+'" fill="'+color+'" r="'+size+'" stroke="white" stroke-width="2"/>';
 const unit=[100,50,20,10,5,2,1,.5,.1].find(v=>v*scale<115)||.1;
 let map=d.routes.filter((q,j)=>j!==i).map(q=>path(q.points,'#cbdcef',q.lap?3:2)).join('');
 map+=path(ps,'white',10)+path(ps,'#0d67f2',5);
 const a=ps[Math.max(0,Math.floor(ps.length*.27)-1)],b=ps[Math.floor(ps.length*.27)];
 const [x,y]=chart(b),angle=Math.atan2(a[1]-b[1],b[0]-a[0])*180/Math.PI;
 map+='<path transform="translate('+x+' '+y+') rotate('+angle+')" d="M-8,-8 L0,0 -8,8" stroke="#043d89" stroke-width="4"/>';
 map+=dot(ps[0],'#00a78c',7)+ps.filter(p=>p[6]).map(p=>dot(p,'#ff754b',5)).join('')+dot(ps[0],'#075ce3',7,'probe');
 map+='<path d="M24 289 v6 h'+(unit*scale)+' v-6" stroke="#597a99" stroke-width="2"/><text x="24" y="281" font-size="13" fill="#40719a">'+unit+' m</text>';
 $('map').querySelector('svg').innerHTML=map;
 const Y=ps.map(p=>p[2]),lo=Math.min(...Y),hi=Math.max(...Y);
 elevation=null;
 $('elev').hidden=hi-lo<.05;
 if(!$('elev').hidden){
   elevation=p=>[+(60+(p[3]-ps[0][3])*630/Math.max(.01,ps[ps.length-1][3]-ps[0][3])).toFixed(2),+(78-(p[2]-lo)*60/(hi-lo)).toFixed(2)];
   let level='';
   for(const y of [lo,hi]){
    const yy=y===lo?78:18;
    level+='<path d="M60 '+yy+' H690" stroke="#dbe7f5" stroke-dasharray="4 4"/><text x="0" y="'+(yy+4)+'" font-size="12" fill="#456781">'+num(y,1)+' m</text>';
   }
   const poly=ps.map(p=>elevation(p).join(',')).join('L');
   level+='<path d="M60 84 L'+poly+' L690 84 Z" fill="#eaf5ff"/><path d="M'+poly+'" fill="none" stroke="#3caffd" stroke-width="3" stroke-linejoin="round"/>';
   const roofs=ps.map((p,k)=>k&&p[7]?'M'+elevation(ps[k-1]).join(',')+'L'+elevation(p).join(','):'').join('');
   if(roofs)level+='<path d="'+roofs+'" fill="none" stroke="#164ca4" stroke-width="3.4" stroke-linecap="round"/>';
   $('elev').querySelector('svg').innerHTML=level+'<circle id="ep" r="6" fill="#075ce3" stroke="white" stroke-width="2"/>';
 }
 $('step').max=ps.length-1;
 const fault=ps.findIndex(p=>p[6]!==0);
 $('step').value=fault>=0?fault:Math.floor(ps.length*.44);
 $('routeInfo').innerHTML='<div class="row spread"><h3>'+esc(title(r.name))+'</h3>'+badge(weather[r.weather]+'天','idle')+'</div>'+
 '<div class="metric">'+num(r.distance,2)+' <span class="unit">m</span></div><div class="sub">'+esc(r.name)+'　·　'+num(r.samples)+' 个采样点</div>'+
 '<div class="details">'+cell('已过航段',r.legs)+cell('峰值速度',num(r.speed,1)+' km/h')+
 cell(r.lap?'闭合偏差':'终点偏差',r.gap===null?'—':num(r.gap*100,2)+' cm')+cell('最大单步高差',r.rise===null?'—':num(r.rise*100,2)+' cm')+'</div>'+
 '<div class="mask"><b>异常样本　'+num(r.invalid)+'</b><br>'+['身体','支撑','头部','镜头'].map((t,k)=>t+' '+num(r.flags[k])).join('　')+'</div>'+
 '<p class="hint">'+(r.lap?'砂地采样 '+num(r.dirt)+' / '+num(r.samples)+(r.coat?'　终点积泥 '+num(Number(r.coat)*100,1)+'%':''):'头部有遮蔽的采样点共 '+num(r.covered)+' 个')+'</p>';
 document.querySelectorAll('#routeTable tbody tr').forEach((row,j)=>row.classList.toggle('selected',i===j));
 const rank=p=>p.name.endsWith('-start')?-1:p.name.endsWith('-end')?999:parseInt(p.name.split('-').pop())||0;
 const pics=d.photos.filter(p=>p.name.startsWith(r.name+'-')).sort((a,b)=>rank(a)-rank(b));
 $('routePics').innerHTML=pics.map((p,k)=>'<button class="sub" data-pic="'+k+'"><img loading="lazy" src="'+esc(p.path)+'" alt="'+esc(title(p.name))+'"><span>'+esc(title(p.name))+'</span></button>').join('');
 $('routePics').querySelectorAll('button').forEach(btn=>btn.onclick=()=>openImage(pics.map(entryOf),+btn.dataset.pic));
 $('routePics').hidden=!pics.length;
 showSample();
}
if(d.routes.length){
 const valid=d.routes.every(r=>r.passed)&&!issues;
 $('runStatus').innerHTML=badge(valid?'已记录路线均通过':'有路线需要复查',valid?'':'issue');
 $('routeSelect').innerHTML=d.routes.map((r,i)=>'<option value="'+i+'">'+esc(title(r.name))+'</option>').join('');
 $('routeTable').innerHTML=table(['路线','天气','水平里程','航段','采样点','异常点','结果'],d.routes.map((r,i)=>
 '<tr><td><button data-route="'+i+'">'+esc(title(r.name))+'</button></td><td>'+weather[r.weather]+'</td><td>'+num(r.distance,2)+' m</td><td>'+esc(r.legs)+'</td><td>'+num(r.samples)+'</td><td>'+num(r.invalid)+'</td><td>'+badge(r.passed?'通过':'复查',r.passed?'':'issue')+'</td></tr>'));
 document.querySelectorAll('[data-route]').forEach(btn=>btn.onclick=()=>{drawRoute(+btn.dataset.route);$('run').scrollIntoView()});
 $('step').oninput=showSample;$('routeSelect').onchange=e=>drawRoute(+e.target.value);drawRoute(0);
}else hide('run');
const c=d.checks;
function result(head,n,unit,bad,note){
 return '<div class="box panel"><div class="row spread"><h3>'+esc(head)+'</h3>'+
 (n?badge(bad?'复查 '+bad:'通过',bad?'issue':''):badge('无记录','idle'))+
 '</div><div class="metric">'+num(n)+' <span class="unit">'+unit+'</span></div><p class="sub">'+esc(note)+'</p></div>';
}
$('counts').innerHTML=result('快捷地点',c.stops,'处',c.invalidStops,'核对到达位置与角色净空')+
 result('几何扫掠',c.geometry,'次',c.invalidGeometry,'按不同步长探测实体阻挡')+
 result('角色挡停',c.contacts,'次',c.invalidContacts,c.error===null?'检查实体两侧':c.error<.1?'最大停距误差小于 0.1 mm':'最大停距误差 '+num(c.error,1)+' mm')+
 result('贴栏起跳',c.jumps,'次',c.invalidJumps,c.clearance===null?'检查跨越和落地':'最小越栏余量 '+num(c.clearance*100,1)+' cm');
if(c.jumps){
 $('flight').innerHTML='<div class="tbl box">'+table(['栏位与方向','挡停位置','起跳位置','最高抬升','越栏余量','落地位置','异常步','结果'],c.jumpRows.map(r=>
 '<tr><td>'+esc(title(r.run))+'　'+(r.sign==='1'?'A':'B')+'</td>'+
 ['stop','takeoff','peak','crossingClearance','landing'].map(k=>'<td>'+num(+r[k],3)+' m</td>').join('')+
 '<td>'+esc(r.invalid)+'</td><td>'+(r.passed==='True'?badge('通过'):badge('复查','issue'))+'</td></tr>'))+'</div>'+
 '<p class="hint">以横梁中心为零，负值在起跳侧。越栏余量取角色脚底基准越过横梁中心时与栏顶的高差。左右脚尖另以 25 mm 半径沿骨骼轨迹扫掠。各项异常步数为 '+
 ['身体','支撑','头部','镜头','左脚尖','右脚尖'].map((k,i)=>k+' '+num(c.flightIssues[i])).join('，')+'。</p>';
}
if(c.contacts){
 $('flight').insertAdjacentHTML('beforeend','<details><summary>查看左右两侧的实体挡停距离</summary><div class="tbl box">'+
 table(['接触位置','方向','行进距离','胶囊半径','停距误差','停稳后漂移','异常步'],c.stationRows.map(r=>
 '<tr><td>'+esc(title(r.name))+'</td><td>'+(r.sign==='1'?'A':'B')+'</td><td>'+num(+r.advance,4)+' m</td><td>'+num(+r.radius,4)+' m</td><td>'+
 num(+r.gapError*1000,2)+' mm</td><td>'+num(+r.drift*1000,2)+' mm</td><td>'+esc(r.invalid)+'</td></tr>'))+'</div></details>');
}
const sw=(d.logs[d.selector]||[]).find(r=>r.switches.length);
if(sw){
 const ids={'10009':'阪神','10006':'东京','10001':'札幌','10103':'川崎'};
 const steps=['川崎',...sw.switches.map(i=>ids[i]||i)].join(' → ');
 const gates=new Set(sw.gates.map(v=>v[0])),distances=new Set(sw.gates.map(v=>v[1]));
 $('selector').innerHTML='<div class="row spread"><h3>赛场选择、赛程与天气</h3>'+(sw.faults===0?badge('通过'):badge('复查','issue'))+'</div>'+
 '<div class="details">'+cell('切换顺序',steps)+cell('天气切换',sw.weather.map(i=>weather[i]).join(' → '))+
 cell(gates.size+' 组终点门 · '+sw.gates.length+' 项起点检查',[...distances].join(' / ')+' m')+
 cell('回到川崎',[sw.toggled?'F8 还原成功':'F8 未确认',sw.reattached?'角色重新加载':'角色待复核'].join('，'))+'</div>';
 $('selector').hidden=false;
}
if(!sw&&!c.contacts&&!c.geometry&&!c.stops&&!c.jumps)hide('collision');
let queue=[],current=0;
function displayImage(i){
 current=(i+queue.length)%queue.length;
 const entry=queue[current];
 $('full').src=entry.path;$('full').alt=entry.label;
 $('original').href=entry.path;
 $('pictureName').textContent=entry.label;
 $('caption').textContent=(current+1)+' / '+queue.length;
}
function openImage(items,i){
 queue=items;displayImage(i);$('zoom').showModal();document.body.style.overflow='hidden';
}
$('closeZoom').onclick=()=>$('zoom').close();
$('zoom').onclose=()=>{document.body.style.overflow=''};
$('prev').onclick=()=>displayImage(current-1);$('next').onclick=()=>displayImage(current+1);
$('zoom').onkeydown=e=>{if(e.key==='ArrowLeft')displayImage(current-1);if(e.key==='ArrowRight')displayImage(current+1)};
if(d.pairs.length){
 $('angles').innerHTML=d.pairs.map((p,i)=>'<option value="'+i+'">'+esc(title(p.name))+'</option>').join('');
 const best=d.pairs.findIndex(p=>p.name==='grandstands');
 if(best!==-1)$('angles').selectedIndex=best;
 const choose=()=>{
  const p=d.pairs[+$('angles').value];
  $('old').src=p.before;$('new').src=p.after;
  const entries=[{path:p.before,label:'原场景 · '+title(p.name)},{path:p.after,label:'川崎重建 · '+title(p.name)}];
  $('openOld').onclick=()=>openImage(entries,0);$('openNew').onclick=()=>openImage(entries,1);
 };
 $('angles').onchange=choose;
 $('split').oninput=e=>document.querySelector('.compare').style.setProperty('--split',e.target.value+'%');
 choose();
}else hide('pair');
function photoName(p){return title(p.station||p.name)}
const entryOf=p=>({path:p.path,label:photoName(p)+'　·　'+p.size});
if(d.photos.length){
 const tabs=['全部',...new Set(d.photos.map(p=>p.family))];
 $('tabs').innerHTML=tabs.map(t=>'<button>'+esc(t)+'</button>').join('');
 const buttons=Array.from($('tabs').children);
 let page=0,category=0;
 function tab(i,n=0){
  buttons.forEach((b,j)=>b.classList.toggle('active',i===j));
  const list=d.photos.filter(p=>!i||p.family===tabs[i]);
  $('countPics').textContent=list.length+' 张　·　点击放大';
  const size=9,total=Math.ceil(list.length/size);
  page=n;category=i;
  $('pages').hidden=total<=1;
  $('pagePrev').disabled=n===0;$('pageNext').disabled=n+1===total;
  $('pageLabel').textContent=(n+1)+' / '+total;
  $('photos').innerHTML=list.slice(n*size,(n+1)*size).map((p,j)=>'<button class="photo box" data-photo="'+j+'"><div><img loading="lazy" src="'+esc(p.path)+'" alt="'+esc(photoName(p))+'"></div><b>'+esc(photoName(p))+'</b><small>'+
    esc((p.weather===null?p.family:weather[p.weather]+'天 / '+times[p.time])+'　·　'+p.size+'　·　'+p.tag)+'</small></button>').join('');
  $('photos').querySelectorAll('[data-photo]').forEach(b=>b.onclick=()=>openImage(list.map(entryOf),page*size+Number(b.dataset.photo)));
 }
 $('pagePrev').onclick=()=>{tab(category,page-1);$('gallery').scrollIntoView()};
 $('pageNext').onclick=()=>{tab(category,page+1);$('gallery').scrollIntoView()};
 buttons.forEach((b,i)=>b.onclick=()=>tab(i));tab(0);
}else hide('gallery');
const hero=['night-stretch','grandstands','infield-night','aerial','finish','overview'].map(name=>d.photos.find(p=>p.name===name)).find(Boolean)||d.photos[0];
const heroEntry=hero?entryOf(hero):d.pairs.length?{path:d.pairs[0].after,label:'川崎重建'}:null;
if(heroEntry){$('cover').src=heroEntry.path;$('cover').hidden=false;$('heroOpen').hidden=false;$('heroOpen').onclick=()=>openImage([heroEntry],0)}
if(d.perf.length){
 const settings=allReports.find(r=>r.settings);
 if(settings)$('quality').textContent=settings.settings;
 $('times').innerHTML=d.perf.map(r=>{
   const high=Math.max(...r.line),pts=r.line.map((t,i)=>(i*560/Math.max(1,r.frames-1)).toFixed(1)+','+(75-t*70/high).toFixed(1)).join(' ');
   return '<div class="panel box"><div class="row spread"><h3>'+esc(title(c.labels[r.spot]||('机位 '+(r.spot+1))))+' · '+(r.spot===0?'移动':'环视')+'</h3><span class="sub">'+num(r.frames)+' 帧 / '+num(r.seconds,2)+' s</span></div>'+
   '<div class="metric">'+num(r.avg,2)+' <span class="unit">平均 FPS</span></div>'+
   '<svg class="spark" viewBox="0 0 560 78" preserveAspectRatio="none" role="img" aria-label="逐帧耗时，最高 '+num(high,2)+' 毫秒"><polyline fill="none" stroke="#0875f3" stroke-width="1.5" points="'+pts+'"/></svg>'+
   '<div class="row spread"><b>P99　'+num(r.p99,2)+' ms</b><b>1% Low　'+num(r.low,2)+' FPS</b></div></div>';
 }).join('');
}else hide('perf');
$('reports').innerHTML=Object.entries(d.logs).map(([tag,list])=>{
 if(!list.length)return '<div class="audit">'+esc(tag)+badge('缺少结束日志','idle')+'</div>';
 return list.map(r=>'<div class="audit"><a href="'+esc(r.path)+'">'+esc(r.file)+' ↗</a><span class="sub">'+(tag===d.selector?'选择器、切场与天气':esc(r.device))+'</span>'+
 (r.faults===null?badge('缺少结束标记','idle'):r.faults?badge(r.faults+' 项失败','issue'):badge('检查通过'))+'</div>'+
 (r.flags.length?'<div class="hint">'+r.flags.map(esc).join('<br>')+'</div>':'')).join('');
}).join('');
if(d.peer){
 const mismatched=Object.keys(d.parity).filter(k=>!d.parity[k]);
 const which=esc(d.motion)+' / '+esc(d.peer);
 const result=mismatched.length?badge('需复查','issue'):badge('逐字节一致');
 const info=mismatched.length?'缺失或不同的文件为 '+mismatched.map(esc).join('、'):Object.keys(d.parity).length+' 份轨迹、接触和构建输入记录';
 $('reports').insertAdjacentHTML('afterbegin','<div class="audit"><b>'+which+'</b><span class="sub">'+info+'</span>'+result+'</div>');
}
$('csv').innerHTML=d.files.map(([link,name])=>'<a href="'+esc(link)+'">'+esc(name)+' ↗</a>').join('');
</script>
</body>
</html>"""

if __name__ == "__main__":
    main()
