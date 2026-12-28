"""Audit Player branch approaches and individual flights. Read-only, Python 3.10+.
python -B Tools/ChukyoChecks.py .../Track --branches .../track12 --jumps .../jump12
Use the racecourse skill for audit_laps.py and audit_links.py.
"""
import argparse
import csv
import itertools
import json
import math
from pathlib import Path
import sys


def rows(path):
    with path.open(encoding="utf-8-sig", newline="") as handle:
        for row in csv.DictReader(handle, strict=True):
            if None in row or None in row.values():
                raise ValueError(f"{path} incomplete row")
            yield row


def numbers(row, fields):
    a = tuple(float(row[key]) for key in fields.split())
    if not all(map(math.isfinite, a)):
        raise ValueError("nonfinite " + fields)
    return a


def require(valid, what):
    if not valid:
        raise ValueError(what)


def unique(path):
    result = {}
    for row in rows(path):
        name = row["name"]
        require(name and name not in result, f"duplicate or missing name in {path}")
        result[name] = row
    return result


def branches(plan, run):
    expected = {}
    for row in rows(plan / "branches.csv"):
        expected.setdefault(row["run"], []).append(numbers(row, "x z y"))
    require(expected, "missing branch plans")
    report = {}
    for name, samples in itertools.groupby(rows(run / "avatar.csv"), lambda r: r["run"]):
        if name.startswith(("lap-", "pace-")):
            continue
        require(name in expected and name not in report, "repeated or unknown branch " + name)
        path = expected[name]
        leg = 0
        previous = None
        distance = rise = step = worst = 0.
        ground = set()
        for frame, row in enumerate(samples, 1):
            where = f"{name} frame {frame}"
            current = numbers(row, "u n height")
            measured, speed = numbers(row, "distance speed")
            ground.add(row["ground"])
            require(int(row["frame"]) == frame, where + " discontinuous frames")
            require(all(row[key] == "True" for key in ("clear", "supported", "headClear", "viewClear")),
                    where + " collider, ground, head or camera")
            target = int(row["leg"])
            require(1 <= target < len(path) and leg <= target <= leg+1, where + " leg sequence")
            if previous is None:
                require(math.dist(current[:2], path[0][:2]) < .001 and abs(current[2]-path[0][2]) <= .28
                        and measured == speed == 0, where + " spawn")
            else:
                if target != leg:
                    gap = math.dist(previous, path[leg])
                    require(gap <= .34, where + " missed waypoint")
                    worst = max(worst, gap)
                delta = math.dist(previous[:2], current[:2])
                dy = abs(current[2]-previous[2])
                require(0 <= measured-distance <= .10 and dy < .185, where + " position jump")
                require(abs(measured-distance-delta) <= .0001 and abs(speed/60-delta) <= .0001,
                        where + " inconsistent speed, travel or position")
                step, rise = max(step, delta), max(rise, dy)
            leg, previous, distance = target, current, measured
        gap = math.dist(previous, path[-1])
        require(leg == len(path)-1 and gap < .23 and distance > 0, name + " endpoint")
        report[name] = dict(samples=frame, legs=leg, metres=distance, end_gap_m=round(gap, 5),
                            max_step_m=round(step, 5), max_rise_m=round(rise, 5),
                            worst_waypoint_m=round(worst, 5), ground=sorted(ground))
    require(expected.keys() == report.keys(), "missing " + str(expected.keys()-report.keys()))
    return report


def jumps(plan, run):
    expected = unique(plan / "jumps.csv")
    summary = unique(run / "jumps.csv")
    require(expected.keys() == summary.keys() == {f"hurdle{i}" for i in range(1, 8)}, "expected seven hurdle IDs")
    report = {}
    for name, samples in itertools.groupby(rows(run / "flight.csv"), lambda r: r["name"]):
        require(name in expected and name not in report, "repeated or unknown jump " + name)
        x, z, dx, dz, depth = numbers(expected[name], "x z dx dz depth")
        stop, drift, press, takeoff, peak, touchdown, end = numbers(
            summary[name], "stop drift press takeoff apex landing end")
        require(-depth*.5-1.24 < stop < -.24 and 0 <= drift < .025 and press < takeoff < -depth*.5,
                name + " failed stop or takeoff")
        require(summary[name]["ok"] == "True" and summary[name]["mask"] == "0", name + " Player reported issue")
        prev, crossed, landing = -25., [], None
        apex, off = 0., None
        for frame, row in enumerate(samples):
            where = f"{name} step {frame}"
            u, v, ground, along, air, sole = numbers(row, "x z y progress air sole")
            require(int(row["step"]) == frame and int(row["mask"]) == 0, where + " step or contact mask")
            require(abs((u-x)*dx+(v-z)*dz-along) < .001 and abs((u-x)*dz-(v-z)*dx) < .05, where + " approach")
            require(-.0001 <= along-prev <= .26 and abs(ground+air-sole) < .001, where + " position or sole")
            require(row["airborne"] in ("True", "False"), where + " air flag")
            if row["airborne"] == "True":
                require(landing is None, where + " unexpected second flight")
                if off is None:
                    off = along
            elif off is not None and landing is None:
                landing = along
            if abs(along) < depth*.5:
                require(row["airborne"] == "True", where + " crossing at ground level")
                crossed.append(air)
            prev, apex = along, max(apex, air)
        require(off is not None and landing is not None and crossed and landing > depth*.5+.31 and prev >= 8.9,
                name + " missing flight, landing or run-out")
        require(max(abs(takeoff-off), abs(peak-apex), abs(touchdown-landing), abs(end-prev)) < .001,
                name + " flight disagrees with summary")
        report[name] = dict(steps=frame+1, stop_m=stop, press_m=press, takeoff_m=off,
                            apex_m=apex, landing_m=landing, end_m=prev, min_air_over_span_m=min(crossed))
    require(expected.keys() == report.keys(), "missing flight samples")
    return report


def controls(plan, run):
    """Validate low-speed stops and genuinely oblique crossings against planned normals."""
    expected = unique(plan / "jumps.csv")
    requested = {(f"hurdle{i}", angle) for i in range(1, 8) for angle in (0, -15, 15)}

    def key(row):
        return row["name"], int(row["angle"])

    summary = {}
    for row in rows(run / "jump-controls.csv"):
        case = key(row)
        require(case in requested and case not in summary, f"unexpected control {case}")
        summary[case] = row
    require(summary.keys() == requested, "expected 21 controls")
    report = {}
    for case, samples in itertools.groupby(rows(run / "control-flight.csv"), key):
        name, angle = case
        label = f"{name}/{angle}"
        require(case in requested and label not in report, "unexpected control flight " + label)
        row = summary[case]
        slow = angle == 0
        x, z, dx, dz, depth = numbers(expected[name], "x z dx dz depth")
        speed, drift, off, peak, landing, end = numbers(row, "speed drift takeoff apex landing end")
        require(row["ok"] == "True" and row["mask"] == "0" and row["slow"] == str(slow),
                "failed control " + label)
        angle_rad = math.radians(angle)
        previous = (-(5 if slow else 25)*math.cos(angle_rad), -(5 if slow else 25)*math.sin(angle_rad))
        apex = 0.
        takeoff = touchdown = None
        crossed = False
        for frame, sample in enumerate(samples):
            where = f"{label} step {frame}"
            require(int(sample["step"]) == frame and sample["mask"] == "0", where + " gap or fault")
            u, v, normal, air = numbers(sample, "x z normal air")
            lateral = (u-x)*dz-(v-z)*dx
            require(abs(normal-(u-x)*dx-(v-z)*dz) < .001, where + " normal")
            require(abs(lateral*math.cos(angle_rad)-normal*math.sin(angle_rad)) < .05,
                    where + " unexpected bearing")
            require(math.dist(previous, (normal, lateral)) <= (.03 if slow else .26), where + " step")
            if sample["airborne"] == "True":
                require(touchdown is None, where + " second flight")
                if takeoff is None:
                    takeoff = normal
            elif takeoff is not None and touchdown is None:
                touchdown = normal
            if normal >= 0:
                crossed = True
            if abs(normal) < depth*.5:
                require(sample["airborne"] == "True", where + " crossed on ground")
            previous = normal, lateral
            apex = max(apex, air)
        require(takeoff is not None and touchdown is not None, label + " no completed jump")
        require(max(abs(takeoff-off), abs(peak-apex), abs(touchdown-landing), abs(end-previous[0])) < .001,
                label + " contact trace and summary disagree")
        if slow:
            require(not crossed and speed < 2 and landing < 0 and end < -.24 and drift < .025,
                    label + " slow jump did not stop")
        else:
            require(crossed and speed >= 8 and landing > depth*.5+.31 and end >= 8.9,
                    label + " incomplete oblique crossing")
        report[label] = dict(steps=frame+1, speed=speed, peak_m=peak, landing_m=landing, end_m=end)
    require(len(report) == len(requested), "missing control trace")
    return report


if __name__ == "__main__":
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("plan", type=Path)
    p.add_argument("--branches", type=Path)
    p.add_argument("--jumps", type=Path)
    p.add_argument("--controls", type=Path)
    args = p.parse_args()
    if not (args.branches or args.jumps or args.controls):
        p.error("provide --branches, --jumps, --controls or a combination")
    try:
        data = {}
        if args.branches:
            data["branches"] = branches(args.plan, args.branches)
        if args.jumps:
            data["jumps"] = jumps(args.plan, args.jumps)
        if args.controls:
            data["controls"] = controls(args.plan, args.controls)
        print(json.dumps(dict(ok=True, **data), ensure_ascii=False, indent=2))
    except (ValueError, KeyError, OSError, csv.Error) as exc:
        print(json.dumps(dict(ok=False, error=str(exc)), ensure_ascii=False), file=sys.stderr)
        sys.exit(1)
