"""C++ 시험용 기준값을 만듭니다: python tools/make_reference.py"""
import csv
import sys
from pathlib import Path

import numpy as np

ROOT = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(ROOT / "notebooks"))
from osteolab import make_phantom, mu  # noqa: E402

i0, area = 2e5, 0.01
sl, sh, bl, bh = mu("soft", 40), mu("soft", 70), mu("bone", 40), mu("bone", 70)
r = sl / sh
bone, soft, label = make_phantom()
rng = np.random.default_rng(42)
low = rng.poisson(i0 * np.exp(-(sl * soft + bl * bone)))
high = rng.poisson(i0 * np.exp(-(sh * soft + bh * bone)))
bmd = (np.log(i0 / np.maximum(low, 1)) - r * np.log(i0 / np.maximum(high, 1))) / (bl - r * bh)
m = label > 0
mean, a = bmd[m].mean(), m.sum() * area
with open(ROOT / "data/reference_scan.csv", "w", newline="") as f:
    w = csv.writer(f)
    w.writerow(["low", "high", "mask", "bmd"])
    w.writerows([int(p), int(q), int(k), f"{v:.12g}"] for p, q, k, v in zip(low.flat, high.flat, m.flat, bmd.flat))
with open(ROOT / "data/reference_params.csv", "w", newline="") as f:
    w = csv.writer(f)
    w.writerow("i0,r,mu_bl,mu_bh,pixel_area,mean,area,bmc".split(","))
    w.writerow([f"{v:.15g}" for v in (i0, r, bl, bh, area, mean, a, mean * a)])
