"""성능 지표. 점수가 클수록 뼈가 있다고 봅니다."""
import numpy as np


def auc(bone_scores, clean_scores):
    """뼈 영상 하나와 뼈 없는 영상 하나를 뽑았을 때 뼈 쪽 점수가 더 클 확률. 같으면 0.5로 셉니다."""
    # 이중 for문으로 먼저 만들어도 됩니다. 모든 쌍을 비교해 평균을 냅니다.
    total = 0 
    for b in bone_scores:
        for c in clean_scores:
            if b > c : 
                total += 1
            elif b == c : 
                total += 0.5
    return total / (len(bone_scores) * len(clean_scores))
    #raise NotImplementedError("직접 구현 5")


def threshold_at_specificity(clean_scores, specificity=0.9):
    """뼈 없는 영상 가운데 specificity 비율 이상이 '정상'(점수 <= 임계값)이 되는 가장 작은 임계값"""
    # 점수를 정렬한 뒤 몇 번째 값인지 계산합니다. 1~10이고 0.9면 9입니다.
    s = np.sort(clean_scores)
    count = int(np.ceil(len(s) * specificity))
    return s[count -1]
    #raise NotImplementedError("직접 구현 6")


def wilson_interval(k, n, z=1.96):
    """비율 k/n의 95% 신뢰구간. 표본이 작을 때 숫자 하나만 쓰지 않기 위해 씁니다."""
    if n == 0:
        return float("nan"), float("nan")
    q = k / n
    mid = (q + z * z / (2 * n)) / (1 + z * z / n)
    half = z / (1 + z * z / n) * np.sqrt(q * (1 - q) / n + z * z / (4 * n * n))
    return float(mid - half), float(mid + half)
