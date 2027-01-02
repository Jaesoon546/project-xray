"""이중에너지 X선 뼈 검출 알고리즘.

입력 low, high는 이미 로그를 취한 감쇠 영상 J = ln(I0/I) 입니다.
처리 순서: 조직 영역 -> 움직임 보정 -> 조직 곡선 빼기 -> 배경 제거 -> 점수(z) -> 판정
"""
from dataclasses import dataclass

import numpy as np
from scipy import ndimage as nd


@dataclass(frozen=True)
class Params:
    tissue_min: float = 0.06   # 이보다 감쇠가 작으면 공기로 봅니다
    erode_px: int = 4          # 조직 가장자리에서 버리는 폭
    motion_sigma: float = 20   # 움직임을 추정하는 창 크기(픽셀). 0이면 보정하지 않음
    motion_iter: int = 4
    signal_sigma: float = 2.5  # 뼈 신호를 부드럽게 하는 크기
    background_sigma: float = 12


@dataclass(frozen=True)
class Result:
    score: np.ndarray   # 픽셀별 z 점수
    bone: np.ndarray    # 조직을 뺀 뒤 남은 뼈 신호
    mask: np.ndarray    # 계산에 쓴 조직 영역
    peak: float
    row: int
    col: int
    max_shift: float    # 추정한 움직임의 최댓값(픽셀)


def tissue_mask(high, p=Params()):
    return nd.binary_erosion(high > p.tissue_min, iterations=p.erode_px)


def fit_tissue(low, high, mask):
    """조직만 있을 때의 관계 low = c0 + c1*high + c2*high^2 의 계수를 최소제곱으로 구합니다."""
    # 1) high[mask]로 조직 픽셀만 고릅니다  2) 열이 1, x, x^2인 행렬을 만듭니다  3) np.linalg.lstsq로 풉니다
    x = high[mask]
    y = low[mask]
    a = np.column_stack([np.ones_like(x), x, x**2])
    coef, *_ = np.linalg.lstsq(a, y, rcond=None)
    return coef
    #raise NotImplementedError("직접 구현 1")


def bone_signal(low, high, coef):
    """조직 곡선으로 예측한 low를 실제 low에서 뺍니다. 뼈가 있으면 양수가 남습니다."""
    predicted = coef[0] + (coef[1] * high) + (coef[2] * high**2)
    return low - predicted
    #raise NotImplementedError("직접 구현 2")


def robust_sigma(values):
    """중앙값 절대편차로 구한 표준편차: 1.4826 * median(|x - median(x)|)"""
    center = np.median(values)
    deviation = 1.4826 * np.median(abs(values - center))
    return deviation
    #raise NotImplementedError("직접 구현 3")


def solve_shift(gxx, gxy, gyy, gxr, gyr):
    """[gxx gxy; gxy gyy][u; v] = [gxr; gyr] 를 풀어 (u, v)를 구합니다."""
    # 미지수 2개, 식 2개입니다. 노트북 01의 두 에너지 식처럼 종이에 먼저 풀어 보세요. 입력은 배열일 수도 있습니다.
    det = gxx * gyy - gxy * gxy 
    u = (gxr * gyy - gyr * gxy) / det 
    v = (gyr * gxx - gxr * gxy) / det
    return u, v
    #raise NotImplementedError("직접 구현 4")


def fit_tissue_robust(low, high, mask, rounds=3):
    """뼈처럼 튀는 픽셀(3 sigma 밖)을 빼고 다시 맞춥니다. (계수, 잔차의 sigma)"""
    use = mask
    for _ in range(rounds):
        coef = fit_tissue(low, high, use)
        r = bone_signal(low, high, coef)
        sigma = robust_sigma(r[mask])
        use = mask & (np.abs(r) < 3 * sigma)
    return coef, sigma


def align_high(low, high, mask, p=Params()):
    """두 촬영 사이에 대상이 움직인 만큼 high를 옮겨 low에 맞춥니다.

    작은 움직임 (u, v)는 잔차를 r = gx*u + gy*v 만큼 만듭니다. 픽셀마다 주변 창에서
    이 식을 최소제곱으로 풀고, 옮긴 뒤 다시 추정하기를 반복합니다.
    """
    rows, cols = np.mgrid[: low.shape[0], : low.shape[1]].astype(float)
    u, v, moved = np.zeros_like(low), np.zeros_like(low), high
    for _ in range(p.motion_iter):
        coef, sigma = fit_tissue_robust(low, moved, mask)
        predicted = nd.gaussian_filter(low - bone_signal(low, moved, coef), 1)
        r = nd.gaussian_filter(low, 1) - predicted
        gy, gx = np.gradient(predicted)
        w = mask / (1 + (r / (4 * sigma)) ** 2)  # 뼈처럼 튀는 곳은 가중치를 낮춤
        gxx, gxy, gyy, gxr, gyr = (nd.gaussian_filter(w * t, p.motion_sigma)
                                   for t in (gx * gx, gx * gy, gy * gy, gx * r, gy * r))
        ridge = max(1e-3 * np.median((gxx + gyy)[mask]), 1e-7)  # 무늬가 없는 곳에서 0으로 나누지 않게
        du, dv = solve_shift(gxx + ridge, gxy, gyy + ridge, gxr, gyr)
        u, v = u + du, v + dv
        moved = nd.map_coordinates(high, [rows + v, cols + u], order=1, mode="nearest")
    return moved, float(np.hypot(u, v)[mask].max())


def local_mean(image, mask, sigma):
    m = mask.astype(float)
    return nd.gaussian_filter(image * m, sigma) / np.maximum(nd.gaussian_filter(m, sigma), 1e-6)


def score_map(image, mask, p=Params()):
    """주변보다 얼마나 튀는지를 잡음 단위(z)로 나타냅니다."""
    d = local_mean(image, mask, p.signal_sigma) - local_mean(image, mask, p.background_sigma)
    values = d[mask]
    return np.where(mask, (d - np.median(values)) / robust_sigma(values), 0.0)


def analyze(low, high, p=Params(), mode="dual"):
    """mode: dual(두 에너지), low 또는 high(한 에너지만, 비교용)"""
    low, high = np.asarray(low, dtype=float), np.asarray(high, dtype=float)
    if low.shape != high.shape or low.ndim != 2:
        raise ValueError("두 영상의 크기가 같아야 합니다.")
    if not (np.isfinite(low).all() and np.isfinite(high).all()):
        raise ValueError("영상에 숫자가 아닌 값이 있습니다.")
    mask = tissue_mask(high, p)
    if mask.sum() < 1000:
        raise ValueError("조직 영역을 찾지 못했습니다.")
    shift = 0.0
    if mode == "dual":
        if p.motion_sigma > 0:
            high, shift = align_high(low, high, mask, p)
        coef, _ = fit_tissue_robust(low, high, mask)
        image = bone_signal(low, high, coef)
    else:
        image = {"low": low, "high": high}[mode]
    z = score_map(image, mask, p)
    row, col = np.unravel_index(z.argmax(), z.shape)
    return Result(z, image, mask, float(z[row, col]), int(row), int(col), shift)
