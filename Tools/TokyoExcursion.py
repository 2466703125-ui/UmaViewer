"""Compose a single public walk connecting independent modules.
Keep everything under Excursion, leaving main survey and baseline untouched.
Rotate player input with -approach-deg, keeping the real surface normal fixed.
"""
from pathlib import Path
from collections import defaultdict
import math
import shutil
import sys
import csv


def export(path, header, values):
    with path.open("w", newline="", encoding="utf-8") as f:
        out = csv.writer(f)
        out.writerow(header.split(","))
        out.writerows(values)


def make(qa):
    points = defaultdict(list)
    for fn in ["Stand/routes.csv", "Link-routes.csv", "Park/routes.csv"]:
        with (qa/fn).open(encoding="utf-8-sig") as f:
            data = csv.reader(f)
            next(data)
            for key, *v in data:
                points[key].append(list(map(float, v)))
    # Start at the bottom of the main gate ramp. Second floor via the paddock,
    # Fuji level 6, Memorial level 6, level 2 link, lower apron and public subway.
    path = (points["stand-parade"][:10] + points["stand-south"][15:16]
            + points["stand-grand"][9:92] + points["stand-link-2"][3:0:-1]
            + points["stand-south"][14:] + points["stand-underpass"][1::-1]
            + points["to-infield"] + points["RoseWalk"])
    target = qa/"Excursion"/"journey"
    for layer in ("Track", "Stand", "Park"):
        (target/layer).mkdir(parents=True, exist_ok=True)
    for f in ["Track/routes.csv", "Park/jumps.csv"]:
        shutil.copyfile(qa/f, target/f)
    for empty in ["Track/branches.csv", "Park/routes.csv", "Link-routes.csv"]:
        export(target/empty, "run,x,y,z", [])
    export(target/"Stand/routes.csv", "run,x,y,z",
           [(run, *pt) for run, seq in [("visitor", path), ("return", path[::-1])] for pt in seq])
    print("public walk", len(path)-1, "legs", round(sum(math.hypot(b[0]-a[0], b[2]-a[2]) for a,b in zip(path,path[1:])), 2), "m")


if __name__ == "__main__":
    make(Path(sys.argv[1]))
