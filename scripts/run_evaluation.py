"""네 가지 방법을 비교합니다: python scripts/run_evaluation.py --dev   (개발용)
                            python scripts/run_evaluation.py --test  (마지막에 한 번만)

임계값은 개발용(train, val)에서만 정하고, 시험용(test)에는 그대로 적용합니다.
"""
import argparse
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
from bonescan.metrics import threshold_at_specificity  # noqa: E402

OUT = ROOT / "results"
THRESHOLDS = OUT / "thresholds.json"
COLORS = ["#9aa5b1", "#5f6b7a", "#e08e2b", "#1f6fb2"]


def figure(rows, summary, name):
    fig, (a, b) = plt.subplots(1, 2, figsize=(11, 4.2))
    x = np.arange(len(summary))
    v = np.array([s["located"] for s in summary]) * 100
    err = np.abs(np.array([[s["located_low"], s["located_high"]] for s in summary]).T * 100 - v)
    a.bar(x, v, 0.6, yerr=err, color=COLORS, capsize=4)
    for i, k in enumerate(v):
        a.text(i + 0.06, k + 1.5, f"{k:.0f}%", ha="left")
    a.set(xticks=x, xticklabels=[s["condition"] for s in summary], ylim=(0, 105), ylabel="Highest score is on the bone (%)",
          title=f"Bone located, n={summary[0]['n_bone']} (95% CI)")
    for s, c in zip(summary, COLORS):
        bone, clean = (np.array([r["peak"] for r in g]) for g in select(rows, s["condition"]))
        t = np.sort(np.concatenate([bone, clean, [np.inf, -np.inf]]))[::-1]
        b.plot([(clean > k).mean() for k in t], [(bone > k).mean() for k in t], color=c, label=f"{s['condition']} (AUC {s['auc']:.2f})")
    b.plot([0, 1], [0, 1], ":", c="0.7")
    b.set(xlabel="False positive rate", ylabel="True positive rate", title="Scan with bone vs without")
    b.legend(frameon=False, loc="lower right")
    for ax in (a, b):
        ax.spines[["top", "right"]].set_visible(False)
    fig.tight_layout()
    fig.savefig(OUT / f"{name}.png", dpi=150)


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    g = p.add_mutually_exclusive_group(required=True)
    g.add_argument("--dev", action="store_true")
    g.add_argument("--test", action="store_true")
    a = p.parse_args()
    name = "dev" if a.dev else "test"
    if a.test and not THRESHOLDS.exists():
        sys.exit("먼저 --dev로 임계값을 정하세요.")
    rows = measure_all(scan_paths("train") + scan_paths("val") if a.dev else scan_paths("test"))
    write_csv(OUT / f"{name}_scans.csv", rows)
    if a.dev:
        t = {c: threshold_at_specificity([r["peak"] for r in select(rows, c)[1]]) for c in CONDITIONS}
        THRESHOLDS.write_text(json.dumps(t, indent=2), encoding="utf-8")
    t = json.loads(THRESHOLDS.read_text(encoding="utf-8"))
    summary = [summarize(rows, c, t[c]) for c in CONDITIONS]
    (OUT / f"{name}_summary.json").write_text(json.dumps(summary, indent=2), encoding="utf-8")
    print(f"{'방법':<16}{'위치 적중':>8}{'AUC':>8}{'민감도':>8}{'특이도':>8}{'임계값':>8}")
    for s in summary:
        print(f"{s['condition']:<16}{s['located']:>10.0%}{s['auc']:>10.2f}{s['sensitivity']:>10.0%}{s['specificity']:>10.0%}{s['threshold']:>10.2f}")
    figure(rows, summary, name)
    print(f"그림: results/{name}.png, 스캔별 값: results/{name}_scans.csv")
