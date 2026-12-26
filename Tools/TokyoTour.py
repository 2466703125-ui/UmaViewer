"""Build the offline, local-only tour using actual Player captures and two runs.
Usage: python Tools/TokyoTour.py QA_DIRECTORY [full4 peer4 perf4 [r4]]
"""
from pathlib import Path
from collections import defaultdict
import csv
import hashlib
import json
import itertools
import math
import struct
import sys


def read(path):
    with path.open(encoding="utf-8-sig", newline="") as f:
        yield from csv.DictReader(f)


def check(ok, message):
    if not ok:
        raise ValueError(message)


def digest(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def png_size(path):
    with path.open("rb") as f:
        head = f.read(24)
    check(head.startswith(b"\x89PNG\r\n\x1a\n"), str(path))
    return struct.unpack(">II", head[16:24])


def bench(seq):
    t = sorted(seq)
    n = len(t)
    check(n == 480 and t[0] > 0, "window samples")
    low = math.ceil(n / 100)
    return dict(frames=n, fps=round(1000*n/sum(t), 3), p95=round(t[math.ceil(.95*n)-1], 3),
                p99=round(t[math.ceil(.99*n)-1], 3), low1=round(1000*low/sum(t[-low:]), 3), max_ms=t[-1])


def build(qa, full="full4", peer="peer4", perf="perf4", extra=None):
    root = qa / full
    hashes = {}
    for name in ["avatar", "flight", "routes", "jumps", "stops-hurdles", "stops"]:
        file = name + ".csv"
        hashes[file] = digest(root / file)
        check(hashes[file] == digest(qa / peer / file), file + " differs across APIs")
    for tag, api in [(full, 11), (peer, 12)]:
        log = (qa / f"{tag}-{api}.log").read_text(encoding="utf-8-sig")
        check(f"2560x1440 Direct3D{api}" in log and "[TokyoQA] Finish faults=0" in log, tag)
    photos = sorted(p.stem for p in root.glob("*.png"))
    for p in [*root.glob("*.png"), qa / "Survey/stock-finish.png"]:
        check(png_size(p) == (2560, 1440), str(p))
    routes = list(read(root / "routes.csv"))
    check(len(routes) == 28, "missing routes")
    sessions = [root]
    all_routes = list(routes)
    if extra:
        visit = qa / "Excursion" / "journey" / (extra + "_0")
        sessions.append(visit)
        extra_rows = list(read(visit / "routes.csv"))
        check([r["run"] for r in extra_rows] == ["visitor", "return"], "journey")
        all_routes.extend(extra_rows)
    lines = defaultdict(list)
    counts = defaultdict(int)
    last = {}
    for row in itertools.chain.from_iterable(read(d / "avatar.csv") for d in sessions):
        run = row["run"]
        check(all(row[k] == "True" for k in ("supported", "clear", "headClear", "viewClear")), run)
        counts[run] += 1
        pt = [round(float(row[k]), 3) for k in ("u", "n", "height", "distance", "speed")]
        last[run] = pt
        if not lines[run] or pt[3] - lines[run][-1][3] >= (2 if run.startswith(("lap-", "pace-")) else .75):
            lines[run].append(pt)
    for r in all_routes:
        key = r["run"]
        check(r["legs"] == r["expected"] and r["ok"] == "True" and counts[key] == int(r["steps"]), key)
        check(all(r[k] == "0" for k in ("body", "head", "view")), key)
        if last[key] != lines[key][-1]:
            lines[key].append(last[key])
    stops = list(read(root / "stops.csv"))
    check(len(stops) == 18 and all(s[k] == "True" for s in stops for k in ("snap", "head", "body", "view")), "stops")
    blocks = list(read(root / "stops-hurdles.csv"))
    jumps = list(read(root / "jumps.csv"))
    check(len(blocks) == len(jumps) == 8 and all(r["ok"] == "True" for r in jumps+blocks), "hurdles")
    flight = list(read(root / "flight.csv"))
    check(all(s[k] == "True" for s in flight for k in ("head", "body", "view")), "jump frames")
    windows = defaultdict(list)
    for v in read(qa / perf / "milliseconds.csv"):
        windows[v["leg"]].append(float(v["ms"]))
    timing = {k: bench(windows[k]) for k in ("0", "6")}
    mesh = list(read(qa / "HNG2.csv"))
    report = dict(runs=[full, peer], sha256=hashes, routes=len(routes), samples=sum(int(r["steps"]) for r in routes),
                  distance=round(sum(float(t["distance"]) for t in routes), 4), photos=len(photos),
                  marks=len(stops), hurdles=len(jumps), flight_samples=len(flight), dx11_window=timing,
                  authored_groups=len(mesh), **{k: sum(int(s[k]) for s in mesh) for k in ("tri","floors","solids")})
    if extra:
        report["journey"] = dict(samples=sum(int(r["steps"]) for r in extra_rows),
                                 lengths_m=[float(r["distance"]) for r in extra_rows],
                                 sha256=digest(visit / "avatar.csv"))
        slow = list(read(visit / "walking-jumps.csv"))
        check(len(slow) == 8 and all(s[k] == "True" for s in slow for k in ("landed","body","head","view","supported"))
              and all(float(s["last"]) < -.24 and float(s["drift"]) < .025 for s in slow), "walking jump")
        report["walking_jumps"] = len(slow)
        for angle in [0, 10, -10, 180]:
            test = visit.parent / f"{extra}_{angle}"
            check("[TokyoQA] Finish faults=0" in test.with_suffix(".log").read_text(encoding="utf-8-sig"), test.name)
            stop = list(read(test / "stops-hurdles.csv"))
            flight = list(read(test / "jumps.csv"))
            check(len(stop) == len(flight) == 8 and all(r["ok"] == "True" for r in stop+flight), str(angle))
            check(all(float(r["angle_deg"]) == angle for r in stop), "bad approach")
            report.setdefault("contacts", {})[angle] = {
                "max_normal_drift_m": max(float(t["drift"]) for t in stop),
                "max_slide_m": max(float(t["lateral_m"]) for t in stop)}
    if not extra:
        report["walking_jumps"] = 0
    data = dict(report=report, root=full, photos=photos, routes=all_routes, lines=lines, stops=stops,
                jumps=jumps, blocks=blocks, faces=list(read(root / "faces.csv")))
    page = Path(__file__).with_suffix(".html").read_text(encoding="utf-8")
    payload = json.dumps(data, separators=(",", ":"), ensure_ascii=False).replace("</", "<\\/")
    html = page.replace("/*PLAYER_JSON*/null", payload).replace("{{RUN}}", full).replace("{{VISIT}}", extra or "")
    check(payload in html, "missing data slot")
    (qa / "东京竞马场巡览.html").write_text(html, encoding="utf-8")
    (qa / "Verified.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    build(Path(sys.argv[1]), *sys.argv[2:])
