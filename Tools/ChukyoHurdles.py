"""Survey the seven temporary hurdles using the Chukyo Player export.
python -B Tools/ChukyoHurdles.py PATH_TO_SURVEY PATH_TO_TRACK [--update]
Run ChukyoTrackSurvey.py first. Reuses its Python dependencies and its
surveyed control lines, not distances transferred from another venue.
"""
import argparse
import csv
from pathlib import Path

import numpy as np
import shapely as sh

from ChukyoTrackSurvey import Barriers, DEFAULT, Surface, norm, outward, unit, write_rows


def calculate(raw, track):
    def load(file, kind):
        with (track / file).open(encoding="utf-8-sig", newline="") as source:
            return np.array([[float(v) for v in row[1:]] for row in csv.reader(source) if row[0] == kind])

    turf = Surface(raw, "turf")
    barriers = Barriers(raw)
    axis = load("axes.csv", "turf")
    branch = load("branches.csv", "turf1600")[:, [0, 2]]
    results, lines = [], []
    # Approximate stations from the post-2012 layout. Number 7 stands
    # in the start pocket. It is not another barrier on the main oval.
    for number, station in enumerate([526, 658, 790, 1073, 1402, 1540, None], 1):
        if station is None:
            origin = branch[14]
            direction = unit(branch[15] - branch[13])
        else:
            s, x, z, dx, dz = axis[np.argmin(abs(axis[:, 0] - station))]
            origin, direction = np.array([x, z]), unit(np.array([dx, dz]))
        transverse = outward(direction)
        # The cross-section may also intersect the dirt rail, the grass
        # pocket's opposite side or barriers on the adjacent corner.
        ray = sh.LineString([origin - 12 * transverse, origin + 36 * transverse])
        hits = []
        for label, tree in barriers.walls.items():
            if not label.endswith("_H") or any(label.startswith(f"rachi_{n:02d}_") for n in DEFAULT):
                continue
            parts = tree.query(ray, predicate="intersects")
            if len(parts):
                hits.extend((sh.get_coordinates(sh.intersection(tree.geometries[parts], ray)) - origin) @ transverse)
        inside = max(v for v in hits if v < .25) + .32
        outside = min(v for v in hits if v > 8.) - .32
        width = outside - inside
        assert 27.5 < width < 31.5, (number, inside, outside)
        p = origin + .5 * (inside + outside) * transverse
        height, depth = {4: (1.20, 1.15), 6: (1.20, 1.80)}.get(number, (1.30, 1.55))
        # Measure the two ends, crown datum, cross fall and local pitch.
        # Check the full footprint rather than assuming a horizontal field.
        across = np.linspace(-width * .5, width * .5, 101)
        along = np.linspace(-depth * .5, depth * .5, 9)
        footprint = p + across[:, None, None] * transverse + along[None, :, None] * direction
        y, miss = turf.heights(footprint.reshape(-1, 2))
        assert miss.max() < .001, (number, miss.max())
        levels = y.reshape(len(across), len(along))
        base = levels[50, 4]
        gx = (levels[-1, 4] - levels[0, 4]) / width
        gz = (levels[50, -1] - levels[50, 0]) / depth
        residual = abs(levels - (base + across[:, None] * gx + along * gz)).max()
        assert residual < .035, (number, residual)
        line = p + np.linspace(-25, 10, 351)[:, None] * direction
        ly, miss = turf.heights(line)
        assert miss.max() < .001 and abs(np.diff(ly)).max() < .02
        check = barriers.check("hurdle" + str(number), line[[0, -1]], DEFAULT)
        print(f"{number}: span {width:.4f} m, max base error {residual:.4f} m,"
              f" clear of rails by {check['min_fence_m']:.3f} m")
        xyz = [p[0], base, p[1]]
        results.append([f"hurdle{number}", *np.round(xyz, 6), *direction.round(8), depth])
        values = ", ".join(f"{v:.8f}f" for v in [*xyz, *direction, width, gx, gz, height, depth])
        lines.append(f"            ({values}),")
    return results, "\n".join(lines)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("survey", type=Path)
    parser.add_argument("track", type=Path)
    parser.add_argument("--update", action="store_true", help="write only the generated rows in the C# implementation")
    args = parser.parse_args()
    rows, code = calculate(args.survey, args.track)
    print(code)
    source = Path(__file__).resolve().parents[1] / "Assets/Scripts/ChukyoHurdles.cs"
    if source.exists():
        original = source.read_text(encoding="utf-8").replace("\r\n", "\n")
        left, rest = original.split("        // BEGIN SURVEY\n")
        old, right = rest.split("        // END SURVEY\n")
        if old.rstrip() != code:
            if not args.update:
                raise ValueError("Survey changed. Inspect the cross sections before using --update.")
            src = left + "        // BEGIN SURVEY\n" + code + "\n        // END SURVEY\n" + right
            source.write_text(src, encoding="utf-8")
    write_rows(args.track / "jumps.csv", "name,x,y,z,dx,dz,depth", rows)
