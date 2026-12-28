"""Validate the opt-in Kawasaki Player traces and tracked surfaces at 2560 x 1440."""

import argparse
import csv
import json
from collections import Counter
from pathlib import Path

import cv2
import numpy as np

from KawasakiSurfaceCheck import patch, read


# Measure opaque material on each side of the runner. Avoid the rubber nosing,
# lane stripe, handrails, character silhouette and its contact shadow.
# Each rectangle is in Unity world metres, taken from the exported HNG2.
def surfaces(rear=False):
    out = {}
    for side in [-1, 1]:
        if rear:
            # The unobstructed stone behind the anti-slip band at the
            # fourth-floor edge. Lower treads are hidden by the upper one.
            out.setdefault("rear", []).append(
                patch([-70.15 + .79 * side, 15.154, 165.407], [.14, 0, 0], [0, 0, .047], 19, 29)
            )
        # Fifth zero-based tread of stand 2, then the interior passage,
        # the 4.5 in 29 grade on its exit, grass beside the ramp and step 2.
        for name, center, across, along in [
            ("stairs", [-44.15 + 0.82 * side, 1.042, 155.61], [0.16, 0, 0], [0, 0, 0.068]),
            ("tunnel", [-128.5 + 1.66 * side, -4.5, 65.6], [0.32, 0, 0], [0, 0, 1.14]),
            (
                "ramp",
                [-128.5 + 1.74 * side, -(27.8 - 9.15) * 4.5 / 29, 27.8],
                [0.32, 0, 0],
                [0, -4.5 / 29, 1],
            ),
            ("lawn", [-115, 0, 46.15 + 1.57 * side], [1.03, 0, 0], [0, 0, 0.40]),
            ("apron", [-87.5 + 1.41 * side, 0.30, 72.66], [0.36, 0, 0], [0, 0, 0.132]),
        ]:
            out.setdefault(name, []).append(patch(center, across, along, 19, 29))
    return {k: np.concatenate(p) for k, p in out.items()}


def table(folder, name):
    with (folder / (name + ".csv")).open(encoding="utf-8-sig", newline="") as src:
        yield from csv.DictReader(src)


def audit(folder):
    (runner,) = table(folder, "runner")
    cameras = {r["name"]: r for r in table(folder, "burst")}
    routes = list(table(folder, "routes"))
    if not routes or any(r["passed"] != "True" or int(r["invalid"]) for r in routes):
        raise ValueError("Incomplete or obstructed route")
    samples = 0
    expected = set()
    observed = set()
    wanted = {(r["run"], r["frame"]): r for r in cameras.values()}
    for row in table(folder, "travel"):
        samples += 1
        key = row["run"], row["frame"]
        if int(row["mask"]):
            raise ValueError(f"Body, support, head or camera failed at {key}")
        if not int(row["frame"]) % 12:
            expected.add(key)
        if key in wanted:
            if float(row["step"]) <= 0.00008 or wanted[key]["leg"] != row["leg"]:
                raise ValueError(f"Not moving on expected leg at {key}")
            del wanted[key]
    if wanted or samples != sum(int(r["samples"]) for r in routes):
        raise ValueError("Missing simulation frames")
    parts, contacts = Counter(), Counter()
    for row in table(folder, "outfit"):
        observed.add((row["run"], row["frame"]))
        parts[row["part"]] += int(row["points"])
        if int(row["hit"]):
            contacts[row["run"] + "/" + row["part"]] += 1
    if not parts["Body"] or expected != observed:
        raise ValueError("Missing skin samples")
    checks = {}
    has_rear = any(row["run"] == "rear-2-2-descent-out" for row in routes)
    for key, points in surfaces(has_rear).items():
        values = []
        for i in range(11):
            name = f"{key}-{i:02d}"
            view = cameras[name]
            if i and (view["run"] != prev["run"] or int(view["frame"]) != int(prev["frame"]) + 1):
                raise ValueError(f"Discontinuous capture {name}")
            prev = view
            x, y = read(view, points)
            image = cv2.imdecode(np.fromfile(folder / (name + ".png"), np.uint8), cv2.IMREAD_COLOR)
            if image is None or image.shape != (1440, 2560, 3):
                raise ValueError(f"Expected a 2K frame at {name}")
            values.append(image[y, x])
        rgb = np.asarray(values, dtype=np.int16)
        delta = np.abs(np.diff(rgb, axis=0)).max(2)
        changes = int((delta > 32).sum())
        checks[key] = dict(
            pairs=delta.size,
            changes=changes,
            peak=int(delta.max()),
            p99=int(np.percentile(delta, 99)),
            passed=changes / delta.size < 0.01,
        )
    return dict(
        runner=runner,
        routes=len(routes),
        steps=samples,
        meters=round(sum(float(r["distance"]) for r in routes), 3),
        samples=len(observed),
        points=dict(parts),
        review=dict(contacts),
        bursts=checks,
    )


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    result = audit(parser.parse_args().folder)
    print(json.dumps(result, indent=2, ensure_ascii=False))
    if result["review"] or not all(c["passed"] for c in result["bursts"].values()):
        raise SystemExit(1)
