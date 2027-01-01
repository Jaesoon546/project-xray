"""촬영 시간(선량)을 줄이면 성능이 얼마나 떨어지는지 봅니다: python scripts/run_exposure.py

같은 닭고기 2개와 뼈 2개(2 mm, 3 mm)를 20, 50, 100, 1000 ms로 찍은 데이터입니다.
뼈 없는 영상이 조건마다 2장뿐이라 특이도는 여기서 구하지 않습니다.
"""
import json
import sys
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent.parent))
from bonescan.data import ROOT, scan_paths  # noqa: E402
from bonescan.evaluate import CONDITIONS, measure_all, select, summarize, write_csv  # noqa: E402

TIMES = [20, 50, 100, 1000]
NAME = "dual + motion"

if __name__ == "__main__":
    out, rows = [], []
    for ms in TIMES:
        r = measure_all(scan_paths(f"exposure_{ms}ms"), {NAME: CONDITIONS[NAME]})
        rows += [dict(exposure_ms=ms, **x) for x in r]
        bone = select(r, NAME)[0]
        s = summarize(r, NAME, 0)
        out.append(dict(exposure_ms=ms, located=s["located"], low=s["located_low"], high=s["located_high"],
                        median_peak_on_bone=float(np.median([x["peak"] for x in bone if x["on_bone"]] or [np.nan])), n=len(bone)))
        print(f"{ms:>5} ms: 위치 적중 {s['located']:.0%} ({s['located_low']:.0%}~{s['located_high']:.0%}), 적중한 뼈의 점수 중앙값 {out[-1]['median_peak_on_bone']:.1f}")
    write_csv(ROOT / "results/exposure_scans.csv", rows)
    (ROOT / "results/exposure_summary.json").write_text(json.dumps(out, indent=2), encoding="utf-8")
    v = np.array([o["located"] for o in out]) * 100
    err = np.abs(np.array([[o["low"], o["high"]] for o in out]).T * 100 - v)
    fig, ax = plt.subplots(figsize=(6, 4))
    ax.errorbar(TIMES, v, err, fmt="o-", capsize=4, color="#1f6fb2")
    ax.set(xscale="log", xticks=TIMES, xticklabels=TIMES, ylim=(0, 105), xlabel="Exposure time (ms)", ylabel="Bone located (%)",
           title=f"2-3 mm bone, n={out[0]['n']} per exposure (95% CI)")
    ax.minorticks_off()
    ax.spines[["top", "right"]].set_visible(False)
    fig.tight_layout()
    fig.savefig(ROOT / "results/exposure.png", dpi=150)
