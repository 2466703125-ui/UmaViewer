"""Two uninterrupted walks: station to station via Memorial B1 and its auditorium.
Use exported stairs instead of vertical approximations. Every point is in Unity XYZ.
"""
import csv
from collections import defaultdict
from pathlib import Path
import math
import sys


def connections(qa):
    routes = defaultdict(list)
    for directory in ["Access", "Stand", "Interior", "Basement"]:
        with (qa/directory/"routes.csv").open(encoding="utf-8-sig") as f:
            for r in csv.DictReader(f):
                routes[r["run"]].append(tuple(float(r[k]) for k in "xyz"))
    # The old skyline billboard crosses the JR path just inside the gate.
    # Include both sides of that junction in every Player photo regression.
    shots = qa / "Access" / "shots.csv"
    with shots.open(encoding="utf-8-sig") as source:
        keep = [r for r in csv.reader(source) if r and not r[0].startswith("cross-west-")]
    with shots.open("w",newline="",encoding="utf-8") as output:
        w = csv.writer(output)
        w.writerows(keep)
        w.writerows([
            ["cross-west-1", -405.321, 10.50, 260.012, -394, 10.50, 267.12, 75],
            ["cross-west-2", -411.78, 10.50, 247.619, -404, 10.45, 260.024, 72],
            ["cross-west-3", -394.28, 10.50, 266.86, -407.77, 10.50, 258.30, 78],
            ["cross-west-4", -405, 29, 287, -405, 9, 254, 65],
            ["cross-west-5", -399, 10.50, 264, -375, 10.32, 269.5, 80],
        ])
    grand, basement = routes["stand-grand"], routes["shop-west-east"]
    assert len(grand) == 102 and len(basement) == 20 and len(routes["hall-keio-entry"]) >= 2
    # From level two via Memorial's return stair, across both basement
    # thresholds and through the aisles, then out through the second well.
    upper = [routes["stand-link-2"][3], *grand[92:101]]
    underground = [*basement[:10], *routes["shop-concessions"], *routes["shop-theatre"], *basement[10:]]
    path = [*routes["access-keio-in"], *routes["hall-keio-entry"], *upper, *underground,
            *upper[::-1], *routes["access-honmachi-out"]]
    points=[]
    for p in path:
        if not points or math.dist(p, points[-1])>.075:
            points.append(p)
    assert max(abs(a[1]-b[1]) for a,b in zip(points,points[1:])) < 4.5
    with (qa/"Connections.csv").open("w",newline="",encoding="utf-8") as f:
        w=csv.writer(f)
        w.writerow(["run","x","y","z"])
        for name,seq in (("visit-keio-b1-jr",points),("visit-jr-b1-keio",points[::-1])):
            for p in seq:
                w.writerow([name,*p])
    print("station excursions",len(points)-1,"legs each",
          round(sum(math.dist(a,b) for a,b in zip(points,points[1:])),2),"m per direction, spatial")


if __name__=="__main__":
    connections(Path(sys.argv[1]))
