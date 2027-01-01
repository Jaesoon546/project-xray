"""손으로 확인할 수 있는 작은 값으로 먼저 시험하고, 마지막에 실제 스캔으로 확인합니다: pytest -v"""
import numpy as np
import pytest

from bonescan.core import (Params, align_high, analyze, bone_signal, fit_tissue, fit_tissue_robust, robust_sigma,
                           solve_shift, tissue_mask)
from bonescan.data import SAMPLES, read_scan
from bonescan.metrics import auc, threshold_at_specificity, wilson_interval


def test_1_fit_tissue_finds_known_curve():
    high = np.array([0.0, 1, 2, 3, 50])
    low = np.array([1, 3.5, 7, 11.5, 0])  # low = 1 + 2*high + 0.5*high^2, 마지막 픽셀은 마스크 밖
    assert np.allclose(fit_tissue(low, high, np.array([True] * 4 + [False])), [1, 2, 0.5])


def test_2_bone_signal_by_hand():
    # 8.5 - (1 + 2*2 + 0.5*2^2) = 1.5
    assert np.allclose(bone_signal(np.array([8.5]), np.array([2.0]), [1, 2, 0.5]), [1.5])


def test_3_robust_sigma_ignores_outlier():
    # 중앙값 3, |x-3| = 2 1 0 1 97, 그 중앙값 1
    assert robust_sigma(np.array([1.0, 2, 3, 4, 100])) == pytest.approx(1.4826)


def test_4_solve_shift_by_hand():
    # 2u + v = 4, u + 3v = 7
    assert np.allclose(solve_shift(2.0, 1.0, 3.0, 4.0, 7.0), (1, 2))


def test_5_auc_by_hand():
    # (3,1) (3,2) (2,1)은 뼈 쪽이 큼, (2,2)는 같음 -> 3.5 / 4
    assert auc([3, 2], [1, 2]) == pytest.approx(0.875)


def test_6_threshold_keeps_enough_clean_scans():
    clean = list(range(1, 11))
    t = threshold_at_specificity(clean, 0.9)
    assert t == 9 and np.mean(np.array(clean) <= t) == 0.9
    assert threshold_at_specificity(clean, 0.85) == 9  # 85% 이상이 되는 가장 작은 값


def test_wilson_interval_stays_between_0_and_1():
    lo, hi = wilson_interval(10, 10)
    assert 0.69 < lo < 0.73 and hi == pytest.approx(1)


def test_motion_correction_finds_known_shift():
    y, x = np.mgrid[:160, :200]
    def tissue(dy): return 0.35 + 0.1 * np.sin((y + dy) / 9) + 0.1 * np.cos(x / 11)
    noise = np.random.default_rng(0).normal(0, 0.003, (2, 160, 200))
    low, high = 1.7 * tissue(1.5) + noise[0], tissue(0) + noise[1]
    mask = tissue_mask(high)
    moved, shift = align_high(low, high, mask)
    assert shift == pytest.approx(1.5, abs=0.3)
    assert fit_tissue_robust(low, moved, mask)[1] < 0.5 * fit_tissue_robust(low, high, mask)[1]


@pytest.mark.parametrize("name", ["181", "201", "221", "248"])
def test_bone_is_located_in_real_scan(name):
    s = read_scan(SAMPLES / f"{name}.npz")
    r = analyze(s.low, s.high)
    rows, cols = np.nonzero(s.truth)
    assert np.hypot(rows - r.row, cols - r.col).min() <= 2


def test_bad_input_is_rejected():
    with pytest.raises(ValueError, match="크기"):
        analyze(np.zeros((20, 20)), np.zeros((20, 21)))
    with pytest.raises(ValueError, match="숫자"):
        analyze(np.full((64, 64), np.nan), np.ones((64, 64)))
    with pytest.raises(ValueError, match="조직"):
        analyze(np.zeros((64, 64)), np.zeros((64, 64)), Params())
