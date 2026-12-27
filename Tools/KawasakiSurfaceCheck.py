"""Kawasaki 2K moving-camera regression. Write shots under an isolated QA directory,
then run a photos-only pass for each Player with -kawasaki-qa pointing there.
Samples are fixed in the scene, not at a fixed screen pixel. Python, OpenCV, NumPy.
"""

from pathlib import Path
import argparse, csv, json
import numpy as np
import cv2


def plan(q):
    q.mkdir(exist_ok=True, parents=True)
    if (q / "links.csv").exists() or (q / "laps.csv").exists():
        raise ValueError("Use a dedicated directory for the motion cameras")
    views = []

    def slide(name, p, a, dx=0.032, dz=0, count=13, angle=50):
        for i in range(count):
            v = [(i - count // 2) * dx, 0, (i - count // 2) * dz]
            views.append(
                [
                    f"{name}-{i:02d}",
                    *[round(x + y, 6) for point in (p, a) for x, y in zip(point, v)],
                    angle,
                    0,
                    1,
                ]
            )

    slide("shop", (-41.68, 2.02, 142.91), (-43.41, 1.15, 146.58), 0.062, 0, 15, 49.53)
    slide("cap", (-116, 6.95, 51), (-126, 0.72, 38), 0.058, 0.023, 15, 49)
    slide("pillar", (-114, 2.9, 56), (-126, 0.62, 46), 0.065, 0.013, 9, 48)
    slide("field", (-119, 1.72, 51), (-130, 0.0, 46), 0.045, 0, 9, 54)
    slide("post", (165, 3.15, -78), (175.116, 3.11, -69.104), 0.22, 0, 5, 39)
    slide("post-edge", (175.116, 3.85, -77), (175.116, 3.85, -69.104), 0.22, 0, 3, 29)
    slide("path", (-116, 6.85, -1.8), (-128, 1, 10), 0.028, 0.025, 1)
    slide("low", (-118, 0.47, -2), (-105, 0.8, -12), 0.04, 0, 1, 54)
    slide("grass", (-58, 1.05, -19), (-59, 1, 16), 0.04, 0, 1, 54)
    views.extend(
        [
            ["mall-sign", 112, 1.7, 102.15, 104, 20.05, 123.65, 40, 0, 1],
            ["mall-front", 104, 19, 103, 104, 20.05, 123.65, 44, 0, 1],
        ]
    )
    with (q / "shots.csv").open("w", encoding="utf8", newline="") as f:
        w = csv.writer(f)
        w.writerow("name,x,y,z,tx,ty,tz,fov,weather,time".split(","))
        w.writerows(views)
    print("station frames", len(views))


def patch(origin, right, up, n=9, m=71):
    return (
        np.array(origin)
        + np.linspace(-1.0, 1.0, n)[:, None, None] * right
        + np.linspace(-1.0, 1.0, m)[None, :, None] * up
    )


# Stay inside faces, never count the silhouette of a column, a tile seam or a rail.
regions = {
    "shop": {
        "trim": patch([-42.8, 1.64, 153.65], [0.065, 0, 0], [0, 1.38, 0]),
        "stair": patch([-48.2, 2.45, 153.65], [0.062, 0, 0], [0, 0.49, 0]),
        "counter": patch([-48.81, 0.55, 154.0], [0.064, 0, 0], [0, 0.41, 0]),
        "desk": patch([-51.2, 0.55, 154.0], [0.64, 0, 0], [0, 0.32, 0]),
    },
    "cap": {
        "covered-wall": patch([-125.36, 0, 44.1], [0.091, 0, 0], [0, 0, 2.4]),
        "opposite-wall": patch([-131.64, 0, 44.1], [0.091, 0, 0], [0, 0, 2.4]),
        "pavement": patch([-125.36, 0, 39.95], [0.09, 0, 0], [0, 0, 0.79]),
        "lawn": patch([-124.57, 0, 44.1], [0.12, 0, 0], [0, 0, 2.4]),
    },
}


def read(frame, points):
    eye = np.array([float(frame[k]) for k in ("x", "y", "z")])
    yaw, pitch, fov = np.deg2rad([float(frame[k]) for k in ("yaw", "pitch", "fov")])
    sy, sp = np.sin(yaw), np.sin(pitch)
    cy, cp = np.cos(yaw), np.cos(pitch)
    matrix = np.array([[cy, 0, -sy], [sy * sp, cp, cy * sp], [sy * cp, -sp, cy * cp]])
    cam = (points.reshape(-1, 3) - eye) @ matrix.T
    assert min(cam[:, 2]) > 0
    xy = cam[:, :2] / cam[:, 2:] * (720 / np.tan(fov * 0.5)) * [1, -1] + [1280, 720]
    assert np.all(xy >= 0) and np.all(xy < [2560, 1440]), (frame["name"], xy.min(0), xy.max(0))
    return xy.astype("int32").T


def audit(folder):
    with (folder / "views.csv").open(encoding="utf-8-sig") as f:
        cameras = {r["name"]: r for r in csv.DictReader(f)}
    results = {}
    for group, parts in regions.items():
        records = {name: [] for name in parts}
        for k in range(15):
            name = f"{group}-{k:02d}"
            pix = cv2.imdecode(np.fromfile(folder / (name + ".png"), np.uint8), cv2.IMREAD_COLOR)
            assert pix.shape == (1440, 2560, 3)
            for key, pts in parts.items():
                x, y = read(cameras[name], pts)
                records[key].append(pix[y, x, ::-1])
        for key, data in records.items():
            rgb = np.asarray(data, dtype=np.int16)
            # A high-contrast swap must occur at a tracked point in neighbouring frames.
            diff = np.abs(np.diff(rgb, axis=0)).max(2)
            results[key] = dict(
                samples=int(diff.size),
                fraction=round(float((diff > 32).mean()), 6),
                p99=int(np.percentile(diff, 99)),
                peak=int(diff.max()),
                median_rgb=np.median(rgb, axis=(0, 1)).tolist(),
            )
    return results


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--plan", action="store_true")
    args = parser.parse_args()
    if args.plan:
        plan(args.directory)
    else:
        result = audit(args.directory)
        print(json.dumps(result, ensure_ascii=False))
        if any(row["fraction"] > 0.01 for row in result.values()):
            raise SystemExit("Flicker detected")
