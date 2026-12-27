"""Audit the local Kawasaki Player at 2560x1440. No changes to the game's materials."""

from pathlib import Path
import argparse, csv, json
import numpy as np
import cv2
from KawasakiSurfaceCheck import read, patch


def plan(q):
    q.mkdir(exist_ok=True, parents=True)
    if (q / "links.csv").exists():
        raise ValueError("Keep the camera checks separate from the route suite")
    rows = []

    def view(name, eye, focus, fov=54, w=0, h=1):
        rows.append([name, *[round(v, 6) for v in eye + focus], fov, w, h])

    for side, z, sign in [("in", 142.009, 1), ("out", 141.971, -1)]:
        for d, t in [(0.057, "pane"), (0.043, "bare")]:
            view(
                "normal-" + side + "-" + t,
                (-65.54, 1.64, z + sign * d),
                (-65.54, 1.64, z - sign * 10),
                43,
            )
    for kind, w, h in [("noon", 0, 1), ("dusk", 0, 2), ("night", 0, 3), ("rain", 2, 1), ("snow", 3, 1)]:
        view("facade-" + kind, (-66.2, 1.64, 136.75), (-63, 1.78, 142), 54, w, h)
        view("lounge-" + kind, (-57, 11.604, 145.23), (-69.5, 10.394, 139.3), 59, w, h)
    view("front", (-65.54, 1.64, 136.75), (-65.54, 1.64, 142), 52)
    view("inside", (-65.54, 1.64, 146.55), (-65.54, 1.64, 142), 52)
    view("entrance", (-57, 1.64, 135), (-57, 1.64, 142), 54)
    view("back", (-136.5, 6.68, 163), (-142, 6.5, 167.1), 54)
    view("wing", (-178.7, 1.62, 134.4), (-184, 1.68, 138), 53)
    view("window", (-117.6, 1.50, 134), (-118.5, 1.72, 139.8), 51)
    view("rear", (-113, 1.61, 171), (-124, 1.66, 167), 47, 1)
    view("seat", (-171.9, 16.69, 139.4), (-162, 15.96, 136.1), 60)
    for key, p, a, dx, dz in [
        ("apron", (-126, 1.65, 75.8), (-120.5, 0.3, 75.8), 0, 0.071),
        ("apron-b", (-49, 1.57, 75.8), (-54.5, 0.3, 75.8), 0, 0.068),
        ("glide", (-65.54, 1.62, 137.84), (-65.54, 1.68, 142), 0.068, 0),
        ("steps", (-44.41, 1.81, 150.63), (-44.19, 1.73, 156.03), 0.045, 0),
        ("tunnel", (-128.5, -2.84, 66.4), (-126, -3.42, 58.3), 0, 0.071),
        ("lawn", (-116, 6.95, 51), (-126, 0.72, 38), 0.058, 0.023),
    ]:
        for i in range(11):

            def shift(x):
                return (x[0] + dx * (i - 5), x[1], x[2] + dz * (i - 5))

            view(key + "-" + str(i).zfill(2), shift(p), shift(a), 49)
    with (q / "shots.csv").open("w", encoding="utf8", newline="") as out:
        w = csv.writer(out)
        w.writerow("name,x,y,z,tx,ty,tz,fov,weather,time".split(","))
        w.writerows(rows)
    print(len(rows))


def audit(q):
    def frame(name):
        im = cv2.imdecode(np.fromfile(q / (name + ".png"), np.uint8), cv2.IMREAD_COLOR)
        if im is None or im.shape != (1440, 2560, 3):
            raise ValueError(name)
        return im

    with (q / "views.csv").open(encoding="utf-8-sig") as src:
        cameras = {r["name"]: r for r in csv.DictReader(src)}
    report = {}
    # The front face is 57 or 43 mm from the eye. The 50 mm near plane
    # clips only the latter. Look perpendicular to the closed panel from
    # both sides. A lens shift of 14 mm has negligible median background
    # drift. The same sky and time are used. Check contrast survives too.
    for side in ["in", "out"]:
        a, b = [
            cv2.resize(
                frame("normal-" + side + "-" + tag), (240, 135), interpolation=cv2.INTER_AREA
            ).astype(float)
            for tag in ["pane", "bare"]
        ]
        change = np.median(abs(a - b).max(2))
        contrast = a.std() / max(b.std(), 1.0)
        report[side] = dict(
            median_change=round(change, 2),
            retained_contrast=round(contrast, 3),
            passed=bool(change >= 7 and 0.48 < contrast < 1.15),
        )
    areas = {
        "apron": patch([-120.5, 0.30, 75.85], [0, 0.22, 0], [0, 0, 2.20]),
        "apron-b": patch([-54.5, 0.30, 75.85], [0, 0.22, 0], [0, 0, 2.20]),
        "steps": patch([-44.15, 0.795, 155.032], [0, 0.04, 0], [0.93, 0, 0]),
        "tunnel": patch([-125.50, -2.65, 58.3], [0, 0.31, 0], [0, 0, 1.97]),
        "lawn": patch([-125.36, 0, 44.1], [0.09, 0, 0], [0, 0, 2.4]),
        # A nearer post occludes the right-hand lozenges as the camera
        # passes it. Track the interiors of the five continuously visible
        # ones at their 220 mm pitch, excluding transparent gaps and edges.
        "glide": np.concatenate(
            [patch([-66.65 + i * 0.22, 1.204, 141.971], [0, 0.012, 0], [0.04, 0, 0]) for i in range(5)]
        ),
    }
    for key, points in areas.items():
        tracks = []
        for i in range(11):
            label = f"{key}-{i:02d}"
            x, y = read(cameras[label], points)
            tracks.append(frame(label)[y, x])
        rgb = np.asarray(tracks, dtype=np.int16)
        diff = np.abs(np.diff(rgb, axis=0)).max(2)
        change = float((diff > 32).mean())
        # A coplanar surface can change abruptly at a particular range even
        # when an individual strafe at one distance is internally stable.
        tint = np.median(rgb[:, :, 1] - rgb[:, :, 2])
        report[key] = dict(
            changes=int((diff > 32).sum()),
            pairs=diff.size,
            fraction=round(change, 5),
            green_minus_red=float(tint),
            passed=bool(change < 0.01 and (not key.startswith("apron") or tint > 16)),
        )
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--plan", action="store_true")
    args = parser.parse_args()
    if args.plan:
        plan(args.folder)
    else:
        report = audit(args.folder)
        print(json.dumps(report, indent=2))
        if not all(item["passed"] for item in report.values()):
            raise SystemExit(1)
