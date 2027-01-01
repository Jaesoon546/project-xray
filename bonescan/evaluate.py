"""여러 스캔을 한꺼번에 분석하고 요약합니다."""
import csv
import os
from concurrent.futures import ProcessPoolExecutor
from functools import partial

import numpy as np
from scipy import ndimage as nd

from .core import Params, analyze
from .data import read_scan
from .metrics import auc, wilson_interval

CONDITIONS = {
    "40 kV only": ("low", Params()),
    "90 kV only": ("high", Params()),
    "dual": ("dual", Params(motion_sigma=0)),
    "dual + motion": ("dual", Params()),
}


def measure(path, conditions=CONDITIONS):
    s = read_scan(path)
    near = nd.binary_dilation(s.truth, iterations=2)  # 표시 경계에서 2픽셀(약 0.6 mm)까지는 맞은 것으로 봄
    rows = []
    for name, (mode, params) in conditions.items():
        r = analyze(s.low, s.high, params, mode)
        rows.append(dict(scan=s.name, condition=name, fillet=s.fillet, bone=s.bone, size_mm=s.size_mm, peak=r.peak,
                         on_bone=bool(near[r.row, r.col]), row=r.row, col=r.col, max_shift=r.max_shift))
    return rows


def measure_all(paths, conditions=CONDITIONS):
    with ProcessPoolExecutor(min(8, os.cpu_count() or 1)) as pool:
        return [row for rows in pool.map(partial(measure, conditions=conditions), paths, chunksize=4) for row in rows]


def select(rows, condition):
    """(뼈 있는 스캔, 뼈 없는 스캔)"""
    r = [x for x in rows if x["condition"] == condition]
    return [x for x in r if x["bone"]], [x for x in r if not x["bone"]]


def summarize(rows, condition, threshold):
    bone, clean = select(rows, condition)
    found = sum(x["peak"] > threshold and x["on_bone"] for x in bone)
    passed = sum(x["peak"] <= threshold for x in clean)
    located = sum(x["on_bone"] for x in bone)
    out = dict(condition=condition, threshold=threshold, n_bone=len(bone), n_clean=len(clean),
               auc=auc([x["peak"] for x in bone], [x["peak"] for x in clean]) if clean else np.nan)
    for name, k, n in (("located", located, len(bone)), ("sensitivity", found, len(bone)), ("specificity", passed, len(clean))):
        lo, hi = wilson_interval(k, n)
        out |= {name: k / n if n else np.nan, f"{name}_low": lo, f"{name}_high": hi}
    return out


def write_csv(path, rows):
    path.parent.mkdir(exist_ok=True)
    with open(path, "w", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, rows[0].keys())
        w.writeheader()
        w.writerows(rows)
